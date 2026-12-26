using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // Every experience the player has: the built-in ones, and the .vrb files in one folder. A file dropped into
    // that folder shows up at the next refresh. Built-in experiences are never written to.
    public sealed class ExperienceLibrary
    {
        // Deleted files are moved here, so a slip of the hand in the headset does not lose anyone's work.
        internal const string DeletedFolder = "Deleted";
        const int MaxFileNameLength = 60;

        readonly PlayerProfile _profile;
        readonly List<LibraryEntry> _entries = new List<LibraryEntry>();
        readonly List<LibraryEntry> _starts = new List<LibraryEntry>();

        public ExperienceLibrary(string folder, PlayerProfile profile)
        {
            Folder = folder;
            _profile = profile;
        }

        public string Folder { get; }
        public PlayerProfile Profile => _profile;
        public IReadOnlyList<LibraryEntry> Entries => _entries;
        // To begin a new experience with. They are not part of the library.
        public IReadOnlyList<LibraryEntry> Starts => _starts;

        public async Awaitable Refresh()
        {
            string index = await ContentFiles.ReadBuiltIn(ContentFiles.BuiltInIndex);
            List<LibraryEntry> entries = ReadIndex(index);
            List<LibraryEntry> starts = ReadStarts(index);
            foreach (LibraryEntry entry in entries)
                entry.Cover = await ContentFiles.ReadBuiltInBytes(ContentFiles.CoverFile(entry.Location));
            foreach (LibraryEntry start in starts)
                start.Cover = await ContentFiles.ReadBuiltInBytes(ContentFiles.CoverFile(start.Location));

            await Awaitable.BackgroundThreadAsync();
            try
            {
                entries.AddRange(ScanFolder());
            }
            finally
            {
                await Awaitable.MainThreadAsync();
            }

            foreach (LibraryEntry entry in entries)
                entry.NeedsNewerPlatform = UsesUnknownBehaviours(entry.Manifest);
            _entries.Clear();
            _entries.AddRange(entries);
            _starts.Clear();
            _starts.AddRange(starts);
        }

        public async Awaitable<ExperiencePackage> Open(LibraryEntry entry)
        {
            if (!entry.IsBuiltIn)
            {
                using FileStream stream = File.OpenRead(entry.Location);
                return VrbFile.Read(stream);
            }

            string json = await ContentFiles.ReadBuiltIn(ContentFiles.ExperienceFile(entry.Location));
            if (json == null)
                throw new FileNotFoundException($"The built-in experience '{entry.Location}' is missing.");
            return new ExperiencePackage
            {
                manifest = entry.Manifest,
                data = ExperienceJson.ParseFile<ExperienceData>(json),
                cover = entry.Cover,
            };
        }

        // Writes a file of the player's own and returns its path. The original stays as it is.
        public async Awaitable<string> Copy(LibraryEntry entry)
        {
            ExperiencePackage package = await Open(entry);
            return SaveNew(MakeCopy(package, package.manifest.name + " (copy)"));
        }

        // Writes over the player's own file. The package brings its data, cover and behaviours.
        public async Awaitable Save(LibraryEntry entry, ExperiencePackage package)
        {
            if (entry.Source != LibrarySource.Mine)
                throw new InvalidOperationException("Only the player's own experiences can be written over.");
            entry.Manifest.behaviours = package.manifest.behaviours;
            entry.Manifest.platform = Application.version;
            package.manifest = entry.Manifest;
            entry.Cover = package.cover;
            await InBackground(() => WriteOver(entry.Location, package));
        }

        // Writes a new file of the player's own, which remembers where it came from.
        public async Awaitable<LibraryEntry> SaveAs(LibraryEntry original, ExperiencePackage package, string name)
        {
            package = MakeOwn(original, package, name);
            string path = null;
            await InBackground(() => path = SaveNew(package));
            return new LibraryEntry(LibrarySource.Mine, path, package.manifest) { Cover = package.cover };
        }

        internal ExperiencePackage MakeOwn(LibraryEntry original, ExperiencePackage package, string name)
        {
            Dictionary<string, int> behaviours = package.manifest.behaviours;
            package.manifest = original.Manifest;
            package = MakeCopy(package, name);
            package.manifest.behaviours = behaviours;
            if (original.Source == LibrarySource.Start)
            {
                // All of it is the player's own.
                package.manifest.remixOf = null;
                package.manifest.description = "";
            }
            return package;
        }

        // Returns where the file is now: it is called like the experience, so it can be found in the folder.
        public async Awaitable<string> Rename(LibraryEntry entry, string name)
        {
            if (entry.IsBuiltIn)
                throw new InvalidOperationException("Built-in experiences cannot be renamed.");
            string path = null;
            await InBackground(() => path = RenameFile(entry.Location, name));
            return path;
        }

        // Packing takes long enough to be felt in the headset.
        static async Awaitable InBackground(Action work)
        {
            await Awaitable.BackgroundThreadAsync();
            try
            {
                work();
            }
            finally
            {
                await Awaitable.MainThreadAsync();
            }
        }

        public void Delete(LibraryEntry entry)
        {
            if (entry.IsBuiltIn)
                throw new InvalidOperationException("Built-in experiences cannot be deleted.");
            string folder = Path.Combine(Folder, DeletedFolder);
            Directory.CreateDirectory(folder);
            File.Move(entry.Location, FreePath(folder, Path.GetFileNameWithoutExtension(entry.Location)));
            _entries.Remove(entry);
        }

        // The same experience under this player's name, remembering whose work it started from.
        internal ExperiencePackage MakeCopy(ExperiencePackage original, string name)
        {
            ExperienceManifest from = original.manifest;
            original.data.name = name;
            return new ExperiencePackage
            {
                manifest = new ExperienceManifest
                {
                    id = Guid.NewGuid().ToString("N"),
                    name = name,
                    author = _profile.name,
                    authorId = _profile.id,
                    description = from.description,
                    platform = Application.version,
                    behaviours = from.behaviours,
                    remixOf = from.authorId == _profile.id
                        ? from.remixOf
                        : new RemixSource { id = from.id, name = from.name, author = from.author },
                },
                data = original.data,
                cover = original.cover,
            };
        }

        // Written beside its final place first, so a crash while saving never leaves half a file in the library.
        internal string SaveNew(ExperiencePackage package)
        {
            Directory.CreateDirectory(Folder);
            string path = FreePath(Folder, FileNameFor(package.manifest.name));
            File.Move(WriteTemporary(path, package), path);
            return path;
        }

        internal static void WriteOver(string path, ExperiencePackage package)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? throw new ArgumentException(path));
            string temporary = WriteTemporary(path, package);
            // Somebody may have moved the old one away in the meantime.
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }

        internal string RenameFile(string path, string name)
        {
            ExperiencePackage package;
            using (FileStream stream = File.OpenRead(path))
                package = VrbFile.Read(stream);
            package.manifest.name = name;
            package.data.name = name;
            // Also when only the case is different, which some file systems do not notice.
            if (string.Equals(FileNameFor(name), Path.GetFileNameWithoutExtension(path), StringComparison.OrdinalIgnoreCase))
            {
                WriteOver(path, package);
                return path;
            }
            string renamed = SaveNew(package);
            File.Delete(path);
            return renamed;
        }

        static string WriteTemporary(string path, ExperiencePackage package)
        {
            string temporary = path + ".tmp";
            using (FileStream stream = File.Create(temporary))
                VrbFile.Write(stream, package);
            return temporary;
        }

        internal List<LibraryEntry> ScanFolder()
        {
            var found = new List<LibraryEntry>();
            if (!Directory.Exists(Folder))
                return found;
            foreach (string path in Directory.GetFiles(Folder, "*" + VrbFile.Extension))
                found.Add(ReadFile(path));
            found.Sort((a, b) => b.Modified.CompareTo(a.Modified));
            return found;
        }

        LibraryEntry ReadFile(string path)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                ExperiencePackage header = VrbFile.ReadHeader(stream);
                if (header.manifest.name.Length == 0)
                    header.manifest.name = Path.GetFileNameWithoutExtension(path);
                return new LibraryEntry(header.manifest.authorId == _profile.id ? LibrarySource.Mine : LibrarySource.Imported,
                    path, header.manifest)
                {
                    Cover = header.cover,
                    Modified = File.GetLastWriteTimeUtc(path),
                };
            }
            catch (Exception exception) when (exception is IOException || exception is InvalidDataException
                                              || exception is NotSupportedException || exception is UnauthorizedAccessException)
            {
                // A broken file is shown as broken; it must not hide the others.
                return new LibraryEntry(LibrarySource.Imported, path,
                    new ExperienceManifest { name = Path.GetFileNameWithoutExtension(path) }) { Error = exception.Message };
            }
        }

        internal static List<LibraryEntry> ReadIndex(string json) =>
            ExperienceJson.Parse<BuiltInIndex>(json).experiences.ConvertAll(entry => new LibraryEntry(LibrarySource.BuiltIn, entry.file, entry.manifest));

        internal static List<LibraryEntry> ReadStarts(string json) =>
            ExperienceJson.Parse<BuiltInIndex>(json).starts.ConvertAll(entry => new LibraryEntry(LibrarySource.Start, entry.file, entry.manifest));

        internal static bool UsesUnknownBehaviours(ExperienceManifest manifest)
        {
            foreach (KeyValuePair<string, int> used in manifest.behaviours)
            {
                if (!BehaviourCatalog.TryGet(used.Key, out BehaviourDefinition definition) || definition.Version < used.Value)
                    return true;
            }
            return false;
        }

        // Names Windows cannot store are cleaned up on every platform, so files can be passed around freely.
        internal static string FileNameFor(string name)
        {
            const string Forbidden = "<>:\"/\\|?*";
            var builder = new StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (builder.Length == MaxFileNameLength)
                    break;
                builder.Append(char.IsControl(c) || Forbidden.IndexOf(c) >= 0 ? '_' : c);
            }
            string file = builder.ToString().Trim(' ', '.');
            if (file.Length == 0)
                return "Experience";
            string stem = file.Split('.')[0].TrimEnd().ToUpperInvariant();
            bool reserved = stem == "CON" || stem == "PRN" || stem == "AUX" || stem == "NUL"
                            || stem.Length == 4 && char.IsDigit(stem[3]) && (stem.StartsWith("COM") || stem.StartsWith("LPT"));
            return reserved ? "_" + file : file;
        }

        static string FreePath(string folder, string name)
        {
            string path = Path.Combine(folder, name + VrbFile.Extension);
            for (int i = 2; File.Exists(path); i++)
                path = Path.Combine(folder, $"{name} {i}{VrbFile.Extension}");
            return path;
        }
    }
}
