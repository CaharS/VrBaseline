using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace VrBaseline.Experiences.Models
{
    // The models of the open experience and those in the player's own folder. Reading one can take seconds, so it
    // happens in the background, one after the other. Everything here is for the main thread.
    public sealed class ModelStore
    {
        readonly string _folder;
        readonly CancellationToken _end;
        // Of the open experience.
        Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();
        readonly Dictionary<string, ModelInfo> _fileInfos = new Dictionary<string, ModelInfo>();
        readonly List<ModelInfo> _own = new List<ModelInfo>();
        readonly Dictionary<string, Model> _models = new Dictionary<string, Model>();
        // Why they could not be read.
        readonly Dictionary<string, string> _failed = new Dictionary<string, string>();
        readonly Dictionary<string, List<Action<Model>>> _waiting = new Dictionary<string, List<Action<Model>>>();
        readonly Queue<string> _queue = new Queue<string>();
        bool _isReading;
        bool _isLooking;
        bool _hasLooked;

        public ModelStore(string folder, CancellationToken end)
        {
            _folder = folder;
            _end = end;
        }

        // There are other models to choose from.
        public event Action Changed;

        public string Folder => _folder;

        // Those in the folder, then those that only the experience has.
        public List<ModelInfo> Known
        {
            get
            {
                var known = new List<ModelInfo>(_own);
                foreach (ModelInfo info in _fileInfos.Values)
                {
                    if (!_own.Exists(own => own.Id == info.Id))
                        known.Add(info);
                }
                return known;
            }
        }

        // Null for one nobody knows.
        public ModelInfo InfoOf(string id) => _own.Find(info => info.Id == id)
            ?? (_fileInfos.TryGetValue(id, out ModelInfo info) ? info : _own.Find(own => own.Id != null && ModelNames.BaseOf(own.Id) == id));

        // Another experience was opened. What the one before needed stays until KeepOnly.
        public void Open(Dictionary<string, byte[]> files)
        {
            _files = files ?? new Dictionary<string, byte[]>();
            _fileInfos.Clear();
            _failed.Clear();
        }

        public bool TryGet(string id, out Model model) => _models.TryGetValue(id, out model);

        public bool HasFailed(string id) => _failed.ContainsKey(id);

        // Answers at some time with the model, or with null when there is none.
        public void Want(string id, Action<Model> onRead)
        {
            if (_models.TryGetValue(id, out Model model) || _failed.ContainsKey(id))
            {
                onRead?.Invoke(model);
                return;
            }
            if (!_waiting.TryGetValue(id, out List<Action<Model>> waiting))
            {
                _waiting.Add(id, waiting = new List<Action<Model>>());
                _queue.Enqueue(id);
            }
            if (onRead != null)
                waiting.Add(onRead);
            if (!_isReading)
                ReadAll();
        }

        // Done when each of them is there or known to be missing.
        public async Awaitable Load(ICollection<string> ids)
        {
            int missing = 0;
            foreach (string id in ids)
            {
                missing++;
                Want(id, _ => missing--);
            }
            while (missing > 0)
                await Awaitable.NextFrameAsync(_end);
        }

        // Gives back what the others take. They are read again when they are needed again.
        public void KeepOnly(ICollection<string> ids)
        {
            var gone = new List<string>();
            var kept = new HashSet<Model>();
            foreach (KeyValuePair<string, Model> entry in _models)
            {
                if (ids.Contains(entry.Key))
                    kept.Add(entry.Value);
                else
                    gone.Add(entry.Key);
            }
            var released = new HashSet<Model>();
            foreach (string id in gone)
            {
                if (!kept.Contains(_models[id]) && released.Add(_models[id]))
                    _models[id].Release();
                _models.Remove(id);
            }
        }

        // The files of these models, to be sent along. Those that are missing are left out.
        public async Awaitable<Dictionary<string, byte[]>> Collect(ICollection<string> ids)
        {
            var files = new Dictionary<string, byte[]>();
            var paths = new Dictionary<string, string>();
            foreach (string id in ids)
            {
                if (_models.TryGetValue(id, out Model model))
                    files.Add(id, model.File);
                else if (Find(id, out string path) is byte[] file)
                    files.Add(id, file);
                else if (path != null)
                    paths.Add(id, path);
            }
            if (paths.Count > 0)
            {
                await Awaitable.BackgroundThreadAsync();
                try
                {
                    foreach (KeyValuePair<string, string> entry in paths)
                        files.Add(entry.Key, File.ReadAllBytes(entry.Value));
                }
                finally
                {
                    await Awaitable.MainThreadAsync();
                }
            }
            // From now on they belong to the experience, whatever happens to the folder.
            foreach (KeyValuePair<string, byte[]> entry in files)
                _files[entry.Key] = entry.Value;
            return files;
        }

        // Puts models of the open experience into the player's own folder, for every experience.
        public void Keep(ICollection<string> ids)
        {
            bool any = false;
            foreach (string id in ids)
            {
                byte[] file = _models.TryGetValue(id, out Model model) ? model.File : Find(id, out _);
                if (file == null || _own.Exists(own => own.Id == id))
                    continue;
                Directory.CreateDirectory(_folder);
                string name = ExperienceLibrary.FileNameFor(ModelNames.TitleOf(id));
                string path = Path.Combine(_folder, name + GlbFile.Extension);
                // Under its whole name, or it would be another model for whatever is made of it.
                if (File.Exists(path))
                    path = Path.Combine(_folder, id + GlbFile.Extension);
                if (!File.Exists(path))
                    File.WriteAllBytes(path, file);
                _own.Add(ModelInfo.ReadFile(path));
                any = true;
            }
            if (any)
                Sort();
        }

        // Looks into the folder again. New ones show up one by one.
        public async Awaitable Look()
        {
            if (_isLooking)
            {
                while (_isLooking)
                    await Awaitable.NextFrameAsync(_end);
                return;
            }
            _isLooking = true;
            try
            {
                var before = new Dictionary<string, ModelInfo>();
                foreach (ModelInfo info in _own)
                    before[info.Path] = info;
                var there = new List<ModelInfo>();
                var others = new List<string>();
                await Awaitable.BackgroundThreadAsync();
                try
                {
                    Directory.CreateDirectory(_folder);
                    foreach (string path in Directory.GetFiles(_folder, "*" + GlbFile.Extension, SearchOption.AllDirectories))
                    {
                        if (before.TryGetValue(path, out ModelInfo info) && info.IsStillAt(new FileInfo(path)))
                            there.Add(info);
                        else
                            others.Add(path);
                    }
                }
                catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
                {
                    Debug.LogWarning($"The models folder cannot be read: {exception.Message}");
                }
                finally
                {
                    await Awaitable.MainThreadAsync();
                }
                _end.ThrowIfCancellationRequested();
                if (there.Count != _own.Count || others.Count > 0)
                {
                    _own.Clear();
                    _own.AddRange(there);
                    _failed.Clear();
                    Sort();
                }
                foreach (string path in others)
                {
                    ModelInfo info = await InBackground(() => ModelInfo.ReadFile(path));
                    _own.Add(info);
                    Sort();
                }

                foreach (string id in new List<string>(_files.Keys))
                {
                    if (_fileInfos.ContainsKey(id) || !_files.TryGetValue(id, out byte[] file))
                        continue;
                    ModelInfo info = await InBackground(() => ModelInfo.ReadContent(id, file));
                    // Another experience may have been opened in the meantime.
                    if (!_files.ContainsKey(id) || _fileInfos.ContainsKey(id))
                        continue;
                    _fileInfos.Add(id, info);
                    Changed?.Invoke();
                }
            }
            finally
            {
                _isLooking = false;
                _hasLooked = true;
            }
        }

        // While the folder is on the shelf anyway.
        public async void LookSoon()
        {
            try
            {
                await Look();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        void Sort()
        {
            _own.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            Changed?.Invoke();
        }

        async Awaitable<T> InBackground<T>(Func<T> work)
        {
            await Awaitable.BackgroundThreadAsync();
            T result;
            try
            {
                result = work();
            }
            finally
            {
                await Awaitable.MainThreadAsync();
            }
            _end.ThrowIfCancellationRequested();
            return result;
        }

        async void ReadAll()
        {
            _isReading = true;
            try
            {
                while (_queue.Count > 0)
                {
                    string id = _queue.Dequeue();
                    Model model = null;
                    try
                    {
                        model = await Read(id);
                    }
                    catch (Exception exception) when (!(exception is OperationCanceledException))
                    {
                        Debug.LogWarning($"The model '{id}' cannot be shown: {exception.Message}");
                        _failed[id] = exception.Message;
                    }
                    if (model != null)
                        _models[id] = model;
                    _waiting.Remove(id, out List<Action<Model>> waiting);
                    foreach (Action<Model> onRead in waiting)
                    {
                        try
                        {
                            onRead(model);
                        }
                        catch (Exception exception)
                        {
                            Debug.LogException(exception);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                _isReading = false;
            }
        }

        async Awaitable<Model> Read(string id)
        {
            byte[] file = Find(id, out string path);
            if (file == null && path == null && !_hasLooked)
            {
                await Look();
                file = Find(id, out path);
            }
            if (file == null && path == null)
                throw new FileNotFoundException("There is no such file.");
            // The same one can be known under two names.
            foreach (Model known in _models.Values)
            {
                if (file != null && ReferenceEquals(known.File, file))
                    return known;
            }

            ModelContent content = await InBackground(() =>
            {
                file ??= File.ReadAllBytes(path);
                return GlbFile.Read(file);
            });
            var model = new Model(ModelNames.BaseOf(id), content, file);
            foreach (int picture in model.PicturesToLoad())
            {
                model.LoadPicture(picture, content.pictures[picture]);
                await Awaitable.NextFrameAsync(_end);
            }
            EntityId mesh = model.Mesh.GetEntityId();
            EntityId hull = model.Hull != null ? model.Hull.GetEntityId() : default;
            bool flat = model.Hull == null;
            return await InBackground(() =>
            {
                Physics.BakeMesh(mesh, false);
                if (!flat)
                    Physics.BakeMesh(hull, true);
                return model;
            });
        }

        // Its file, or where it is in the folder. A model that was changed since is taken by its name.
        byte[] Find(string id, out string path)
        {
            path = null;
            if (_files.TryGetValue(id, out byte[] file))
                return file;
            path = _own.Find(info => info.Id == id)?.Path;
            if (path != null)
                return null;
            string name = ModelNames.BaseOf(id);
            foreach (KeyValuePair<string, byte[]> entry in _files)
            {
                if (ModelNames.BaseOf(entry.Key) == name)
                    return entry.Value;
            }
            path = _own.Find(info => info.Id != null && ModelNames.BaseOf(info.Id) == name)?.Path;
            return null;
        }

        // For tests and for whoever is in no hurry: read here and now.
        internal Model Add(string id, byte[] file)
        {
            ModelContent content = GlbFile.Read(file);
            var model = new Model(ModelNames.BaseOf(id), content, file);
            foreach (int picture in model.PicturesToLoad())
                model.LoadPicture(picture, content.pictures[picture]);
            _models[id] = model;
            return model;
        }
    }
}
