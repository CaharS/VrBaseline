using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json.Linq;
using VrBaseline.Experiences.Models;

namespace VrBaseline.Experiences
{
    // A .vrb file is a zip with an experience, its manifest, its cover and its models. Files come from strangers:
    // only known entries are read, straight into memory, and never past the limits. The same files can lie open in
    // a folder, see LevelFolder.
    public static class VrbFile
    {
        public const string Extension = ".vrb";
        public const int Format = 1;

        internal const string ManifestEntry = "manifest.json";
        internal const string ExperienceEntry = "experience.json";
        internal const string CoverEntry = "cover.jpg";
        internal const string ModelsFolder = "models/";
        internal const int MaxManifestBytes = 256 * 1024;
        internal const int MaxExperienceBytes = 16 * 1024 * 1024;
        internal const int MaxCoverBytes = 2 * 1024 * 1024;
        internal const int MaxObjects = 5000;
        internal const int MaxModels = 1000;
        internal const long MaxModelBytes = 1024L * 1024 * 1024;
        public const int MaxNameLength = 60;
        const int MaxDescriptionLength = 500;

        static readonly UTF8Encoding s_Utf8 = new UTF8Encoding(false);

        public static void Write(Stream stream, ExperiencePackage package)
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, true);
            foreach ((string name, byte[] content) in Compose(package, (_, _) => true))
                WriteEntry(archive, name, content, name == CoverEntry ? CompressionLevel.NoCompression
                    : name.StartsWith(ModelsFolder, StringComparison.Ordinal) ? CompressionLevel.Fastest : CompressionLevel.Optimal);
        }

        // The files an experience consists of, by their names. Models get short ones, as long as there is no other
        // of that name. isFree: whether a model may be written there.
        internal static List<(string Name, byte[] Content)> Compose(ExperiencePackage package, Func<string, byte[], bool> isFree)
        {
            package.manifest.format = Format;
            var names = new Dictionary<string, string>();
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var files = new List<(string, byte[])>();
            // What it refers to without having it keeps its name, and nothing else may get that.
            foreach (JObject node in package.data.objects.Values)
                ModelNames.Collect(node, taken);
            foreach (JObject node in package.data.templates.Values)
                ModelNames.Collect(node, taken);
            taken.ExceptWith(package.models.Keys);
            long total = 0;
            foreach (KeyValuePair<string, byte[]> model in package.models)
            {
                string name = ExperienceLibrary.FileNameFor(ModelNames.BaseOf(model.Key));
                if (taken.Contains(name) || !isFree(ModelsFolder + name + GlbFile.Extension, model.Value))
                    name = model.Key;
                taken.Add(name);
                names.Add(model.Key, name);
                total += model.Value.Length;
                files.Add((ModelsFolder + name + GlbFile.Extension, model.Value));
            }
            if (total > MaxModelBytes || package.models.Count > MaxModels)
                throw new InvalidDataException("Its models are too large for one file.");

            byte[] data = s_Utf8.GetBytes(ExperienceJson.Write(ModelNames.Rename(package.data, names)));
            if (data.Length > MaxExperienceBytes)
                throw new InvalidDataException("The experience is too large for one file.");
            files.Insert(0, (ManifestEntry, s_Utf8.GetBytes(ExperienceJson.Write(package.manifest))));
            files.Insert(1, (ExperienceEntry, data));
            if (package.cover != null && package.cover.Length > 0)
                files.Add((CoverEntry, package.cover));
            return files;
        }

        // Throws InvalidDataException for damaged files and NotSupportedException for ones from a newer platform.
        public static ExperiencePackage Read(Stream stream) => Read(stream, true);

        // Manifest and cover only.
        public static ExperiencePackage ReadHeader(Stream stream) => Read(stream, false);

        static ExperiencePackage Read(Stream stream, bool withData)
        {
            try
            {
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read, true);
                var package = new ExperiencePackage
                {
                    manifest = ReadManifest(ReadEntry(archive, ManifestEntry, MaxManifestBytes)
                                            ?? throw new InvalidDataException("There is no manifest.")),
                    cover = ReadEntry(archive, CoverEntry, MaxCoverBytes),
                };
                if (!withData)
                    return package;
                package.data = ReadData(ReadEntry(archive, ExperienceEntry, MaxExperienceBytes)
                                        ?? throw new InvalidDataException("There is no experience."));
                var models = new Dictionary<string, byte[]>();
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if (IsModel(entry.FullName, out string name))
                        models[name] = Unpack(entry, GlbFile.MaxBytes);
                    CheckModels(models);
                }
                TakeModels(package, models);
                return package;
            }
            catch (Exception exception) when (!(exception is NotSupportedException) && !(exception is IOException))
            {
                throw new InvalidDataException("This file is damaged or is not an experience.", exception);
            }
        }

        static bool IsModel(string entry, out string name)
        {
            name = null;
            if (!entry.StartsWith(ModelsFolder, StringComparison.Ordinal) || !entry.EndsWith(GlbFile.Extension, StringComparison.OrdinalIgnoreCase))
                return false;
            name = entry.Substring(ModelsFolder.Length, entry.Length - ModelsFolder.Length - GlbFile.Extension.Length);
            return name.Length > 0 && name.IndexOfAny(new[] { '/', '\\' }) < 0;
        }

        internal static void CheckModels(Dictionary<string, byte[]> models)
        {
            long total = 0;
            foreach (byte[] model in models.Values)
                total += model.Length;
            if (total > MaxModelBytes || models.Count > MaxModels)
                throw new InvalidDataException("There are too many models.");
        }

        // models: by the names of their files.
        internal static void TakeModels(ExperiencePackage package, Dictionary<string, byte[]> models)
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, byte[]> model in models)
            {
                string id = ModelNames.IdFor(model.Key, model.Value);
                names[model.Key] = id;
                package.models[id] = model.Value;
            }
            package.data = ModelNames.Rename(package.data, names);
        }

        internal static ExperienceData ReadData(byte[] json)
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(ReadText(json));
            if (data.objects.Count > MaxObjects)
                throw new InvalidDataException($"There are more than {MaxObjects} objects.");
            return data;
        }

        // Editors like to begin files with a mark.
        static string ReadText(byte[] file) => s_Utf8.GetString(file).TrimStart('\uFEFF');

        internal static ExperienceManifest ReadManifest(byte[] json)
        {
            JObject file = JObject.Parse(ReadText(json));
            int format = file.Value<int?>("format") ?? 1;
            if (format > Format)
                throw new NotSupportedException("This experience needs a newer version of the platform.");
            var manifest = ExperienceJson.To<ExperienceManifest>(file);
            manifest.format = Format;
            manifest.name = Clean(manifest.name, MaxNameLength);
            manifest.author = Clean(manifest.author, MaxNameLength);
            manifest.description = Clean(manifest.description, MaxDescriptionLength);
            manifest.behaviours ??= new Dictionary<string, int>();
            if (manifest.remixOf != null)
            {
                manifest.remixOf.name = Clean(manifest.remixOf.name, MaxNameLength);
                manifest.remixOf.author = Clean(manifest.remixOf.author, MaxNameLength);
            }
            return manifest;
        }

        internal static string Clean(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
                return "";
            var builder = new StringBuilder(Math.Min(text.Length, maxLength));
            foreach (char c in text)
            {
                if (builder.Length == maxLength)
                    break;
                builder.Append(char.IsControl(c) ? ' ' : c);
            }
            return builder.ToString().Trim();
        }

        static void WriteEntry(ZipArchive archive, string name, byte[] content, CompressionLevel compression)
        {
            using Stream entry = archive.CreateEntry(name, compression).Open();
            entry.Write(content, 0, content.Length);
        }

        // The size written in the archive can lie, so what comes out is counted. Null when there is no such entry.
        static byte[] ReadEntry(ZipArchive archive, string name, int maxBytes)
        {
            ZipArchiveEntry entry = archive.GetEntry(name);
            return entry != null ? Unpack(entry, maxBytes) : null;
        }

        static byte[] Unpack(ZipArchiveEntry entry, int maxBytes)
        {
            using Stream source = entry.Open();
            using var content = new MemoryStream();
            var buffer = new byte[64 * 1024];
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (content.Length + read > maxBytes)
                    throw new InvalidDataException($"{entry.FullName} is too large.");
                content.Write(buffer, 0, read);
            }
            return content.ToArray();
        }
    }
}
