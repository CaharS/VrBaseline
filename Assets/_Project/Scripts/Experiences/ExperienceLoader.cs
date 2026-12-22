using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VrBaseline.Experiences
{
    // Builds an experience file into the scene and writes it back.
    public class ExperienceLoader : MonoBehaviour
    {
        const int MaxParts = 20000;

        [SerializeField] ObjectPalette _palette;
        [Tooltip("Built-in experience to load at the start, for test scenes. Empty when something else decides.")]
        [SerializeField] string _experience;

        readonly Dictionary<string, ExperienceObject> _objects = new Dictionary<string, ExperienceObject>();
        readonly SceneryMerger _scenery = new SceneryMerger();
        TemplateLibrary _platform = new TemplateLibrary();
        TemplateLibrary _personal = new TemplateLibrary();
        ExperienceData _data;
        TemplateResolver _resolver;
        GameObject _root;

        public event Action Loaded;

        public IReadOnlyDictionary<string, ExperienceObject> Objects => _objects;
        public ObjectBuilder Builder { get; private set; }
        public bool IsLoaded => _root != null;

        async void Start()
        {
            if (string.IsNullOrEmpty(_experience))
                return;
            try
            {
                await Load(_experience);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        public async Awaitable Load(string builtIn)
        {
            await LoadTemplates();
            string file = await ContentFiles.ReadBuiltIn(ContentFiles.ExperienceFile(builtIn));
            destroyCancellationToken.ThrowIfCancellationRequested();
            if (file == null)
            {
                Debug.LogError($"There is no built-in experience named '{builtIn}'.", this);
                return;
            }
            Build(ExperienceJson.ParseFile<ExperienceData>(file));
        }

        // Needed once before Build, and again when the player's own templates changed outside the app.
        public async Awaitable LoadTemplates()
        {
            string platform = await ContentFiles.ReadBuiltIn(ContentFiles.PlatformTemplates);
            destroyCancellationToken.ThrowIfCancellationRequested();
            string personal = ContentFiles.ReadPersonal(ContentFiles.PersonalTemplates);
            _platform = platform != null ? ExperienceJson.ParseFile<TemplateLibrary>(platform) : new TemplateLibrary();
            _personal = personal != null ? ExperienceJson.ParseFile<TemplateLibrary>(personal) : new TemplateLibrary();
        }

        // The experience's own templates win over the player's, the player's over the platform's.
        public void Build(ExperienceData data)
        {
            Unload();
            _data = data;
            _resolver = new TemplateResolver(data.templates, _personal.templates, _platform.templates);
            _root = new GameObject("Experience " + data.name);
            _root.transform.SetParent(transform, false);
            Builder = new ObjectBuilder(_resolver, _palette, _root.transform);

            int parts = 0;
            foreach (KeyValuePair<string, JObject> entry in data.objects)
            {
                try
                {
                    ObjectData resolved = _resolver.Resolve(entry.Value);
                    if (!resolved.enabled)
                        continue;
                    parts += resolved.CountParts();
                    if (parts > MaxParts)
                    {
                        Debug.LogError($"The experience has more than {MaxParts} parts, the rest is left out.", this);
                        break;
                    }
                    _objects.Add(entry.Key, Builder.Build(entry.Key, resolved));
                }
                catch (Exception exception)
                {
                    // One broken object must not take the rest of the experience with it.
                    Debug.LogError($"Object '{entry.Key}' could not be built: {exception.Message}", this);
                }
            }
            ObjectBuilder.Link(_root, path => FindObject(_objects, path), data.links);

            if (data.settings != null)
            {
                var source = FindAnyObjectByType<ExperienceSettingsSource>();
                if (source != null)
                    source.Replace(data.settings);
            }
            foreach (ExperienceObject built in _objects.Values)
                built.gameObject.SetActive(true);
            _scenery.Merge(_objects.Values, _root.transform);
            TeleportSurfaces.Add(_root.transform);
            Loaded?.Invoke();
        }

        public void Unload()
        {
            _objects.Clear();
            _scenery.Release();
            if (_root != null)
            {
                // Held and seated objects are not under the root: XRI unparents them while selected.
                foreach (ExperienceObject built in FindObjectsByType<ExperienceObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (built.TryGetComponent(out XRGrabInteractable grab))
                        grab.retainTransformParent = false;
                    if (built.transform.parent == null)
                        Destroy(built.gameObject);
                }
                Destroy(_root);
            }
            _root = null;
            Builder = null;
        }

        // The experience as it stands, ready to be written. Objects that failed to build keep their old data.
        public ExperienceData Capture()
        {
            var objects = new Dictionary<string, JObject>();
            foreach (KeyValuePair<string, JObject> entry in _data.objects)
            {
                if (!_objects.TryGetValue(entry.Key, out ExperienceObject built) || built == null)
                {
                    objects.Add(entry.Key, entry.Value);
                    continue;
                }
                built.CapturePose();
                objects.Add(entry.Key, _resolver.Reduce(built.Data));
            }

            var captured = new ExperienceData
            {
                name = _data.name,
                settings = _data.settings,
                spawn = _data.spawn,
                environment = _data.environment,
                templates = new Dictionary<string, JObject>(_data.templates),
                objects = objects,
                links = _data.links,
            };
            BundlePersonalTemplates(captured);
            return captured;
        }

        // Makes an object available everywhere as the player's own template.
        public void SaveTemplate(string id, ObjectData data)
        {
            if (_platform.templates.ContainsKey(id))
                throw new ArgumentException($"'{id}' is a platform template and cannot be replaced.");
            JObject template = _resolver.Reduce(data);
            template.Remove("position");
            template.Remove("rotation");
            _personal.templates[id] = template;
            ContentFiles.WritePersonal(ContentFiles.PersonalTemplates, ExperienceJson.Write(_personal));
        }

        // The file must open on a platform that does not have this player's library.
        void BundlePersonalTemplates(ExperienceData experience)
        {
            foreach (string id in TemplateUsage.Collect(experience, _resolver))
            {
                if (!experience.templates.ContainsKey(id) && _personal.templates.TryGetValue(id, out JObject template))
                    experience.templates.Add(id, template);
            }
        }

        // Splits off the object's id: "car/wheel" is the part "wheel" of the object "car".
        internal static ExperienceObject FindObject(IReadOnlyDictionary<string, ExperienceObject> objects, string path)
        {
            int slash = path.IndexOf('/');
            string id = slash < 0 ? path : path.Substring(0, slash);
            if (!objects.TryGetValue(id, out ExperienceObject built))
                return null;
            return slash < 0 ? built : built.FindPart(path.Substring(slash + 1));
        }
    }
}
