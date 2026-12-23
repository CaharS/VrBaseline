using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences
{
    // A .vrb file is a zip with an experience, its manifest and its cover. Files come from strangers: only
    // known entries are read, straight into memory, and never past the limits.
    public static class VrbFile
    {
        public const string Extension = ".vrb";
        public const int Format = 1;

        internal const string ManifestEntry = "manifest.json";
        internal const string ExperienceEntry = "experience.json";
        internal const string CoverEntry = "cover.jpg";
        internal const int MaxManifestBytes = 256 * 1024;
        internal const int MaxExperienceBytes = 16 * 1024 * 1024;
        internal const int MaxCoverBytes = 2 * 1024 * 1024;
        internal const int MaxObjects = 5000;
        public const int MaxNameLength = 60;
        const int MaxDescriptionLength = 500;

        static readonly UTF8Encoding s_Utf8 = new UTF8Encoding(false);

        public static void Write(Stream stream, ExperiencePackage package)
        {
            package.manifest.format = Format;
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create, true);
            byte[] data = s_Utf8.GetBytes(ExperienceJson.Write(package.data));
            if (data.Length > MaxExperienceBytes)
                throw new InvalidDataException("The experience is too large for one file.");
            WriteEntry(archive, ManifestEntry, s_Utf8.GetBytes(ExperienceJson.Write(package.manifest)), CompressionLevel.Optimal);
            WriteEntry(archive, ExperienceEntry, data, CompressionLevel.Optimal);
            if (package.cover != null && package.cover.Length > 0)
                WriteEntry(archive, CoverEntry, package.cover, CompressionLevel.NoCompression);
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
                byte[] manifest = ReadEntry(archive, ManifestEntry, MaxManifestBytes)
                                  ?? throw new InvalidDataException("There is no manifest.");
                var package = new ExperiencePackage
                {
                    manifest = ReadManifest(s_Utf8.GetString(manifest)),
                    cover = ReadEntry(archive, CoverEntry, MaxCoverBytes),
                };
                if (withData)
                {
                    byte[] data = ReadEntry(archive, ExperienceEntry, MaxExperienceBytes)
                                  ?? throw new InvalidDataException("There is no experience.");
                    package.data = ExperienceJson.ParseFile<ExperienceData>(s_Utf8.GetString(data));
                    if (package.data.objects.Count > MaxObjects)
                        throw new InvalidDataException($"There are more than {MaxObjects} objects.");
                }
                return package;
            }
            catch (Exception exception) when (!(exception is NotSupportedException) && !(exception is IOException))
            {
                throw new InvalidDataException("This file is damaged or is not an experience.", exception);
            }
        }

        static ExperienceManifest ReadManifest(string json)
        {
            JObject file = JObject.Parse(json);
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
            if (entry == null)
                return null;
            using Stream source = entry.Open();
            using var content = new MemoryStream();
            var buffer = new byte[16 * 1024];
            int read;
            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                if (content.Length + read > maxBytes)
                    throw new InvalidDataException($"{name} is too large.");
                content.Write(buffer, 0, read);
            }
            return content.ToArray();
        }
    }
}
