using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace VrBaseline.Experiences.Models
{
    // What is known about a model without having it ready to be drawn.
    public sealed class ModelInfo
    {
        const int HeavyTriangles = 100_000;
        const int HeavySurfaces = 20;
        const long HeavyBytes = 50 * 1024 * 1024;
        // Models made in centimetres or inches come out as large as a street or as small as a crumb.
        const float LongestPlaced = 50f;
        const float ShortestPlaced = 0.05f;

        // Null when the file cannot be read; then there is an error.
        public string Id { get; private set; }
        public string Name { get; private set; }
        public string Error { get; private set; }
        public int Triangles { get; private set; }
        public int Surfaces { get; private set; }
        public long Bytes { get; private set; }
        // In metres, as it is in the file.
        public Vector3 Size { get; private set; }

        // In the player's own folder; null for one that only the open experience has.
        internal string Path { get; private set; }
        internal DateTime Modified { get; private set; }

        public bool IsHeavy => Triangles > HeavyTriangles || Surfaces > HeavySurfaces || Bytes > HeavyBytes;

        // The size to begin with.
        public Vector3 PlacedSize
        {
            get
            {
                float longest = LongestOf(Size);
                float factor = longest > LongestPlaced || longest < ShortestPlaced ? 1f / longest : 1f;
                return Vector3.Max(Size * factor, Vector3.one * ObjectSizing.Shortest);
            }
        }

        public string Description
        {
            get
            {
                if (Error != null)
                    return Error;
                string triangles = $"{Short(Triangles)} triangles";
                if (IsHeavy)
                    return $"Heavy: {triangles}, {Surfaces} {(Surfaces == 1 ? "material" : "materials")}, {Bytes / (1024f * 1024f):0} MB. The game may stutter.";
                Vector3 size = PlacedSize;
                string text = string.Format(CultureInfo.InvariantCulture, "{0:0.##} x {1:0.##} x {2:0.##} m, {3}", size.x, size.y, size.z, triangles);
                return LongestOf(size) == LongestOf(Size) ? text : text + ". Its own size was too odd.";
            }
        }

        internal static float LongestOf(Vector3 size) => Mathf.Max(size.x, Mathf.Max(size.y, size.z));

        public static string Short(int count) =>
            count >= 1_000_000 ? (count / 1_000_000f).ToString("0.#", CultureInfo.InvariantCulture) + "M"
            : count >= 10_000 ? count / 1000 + "k" : count.ToString(CultureInfo.InvariantCulture);

        // Safe on any thread.
        internal static ModelInfo ReadFile(string path)
        {
            var info = new ModelInfo { Path = path, Name = VrbFile.Clean(System.IO.Path.GetFileNameWithoutExtension(path), VrbFile.MaxNameLength) };
            try
            {
                var file = new FileInfo(path);
                info.Modified = file.LastWriteTimeUtc;
                info.Bytes = file.Length;
                if (file.Length > GlbFile.MaxBytes)
                    throw new InvalidDataException($"This file is larger than {GlbFile.MaxBytes / (1024 * 1024)} MB.");
                byte[] content = File.ReadAllBytes(path);
                info.Fill(GlbFile.Read(content));
                info.Id = ModelNames.IdFor(info.Name, content);
            }
            catch (Exception exception) when (exception is IOException || exception is InvalidDataException || exception is UnauthorizedAccessException)
            {
                info.Error = exception.Message;
                // It may still be on its way into the folder.
                if (!(exception is InvalidDataException))
                    info.Modified = default;
            }
            return info;
        }

        // Of the open experience. Safe on any thread.
        internal static ModelInfo ReadContent(string id, byte[] file)
        {
            var info = new ModelInfo { Id = id, Name = ModelNames.TitleOf(id), Bytes = file.Length };
            try
            {
                info.Fill(GlbFile.Read(file));
            }
            catch (InvalidDataException exception)
            {
                info.Error = exception.Message;
            }
            return info;
        }

        internal bool IsStillAt(FileInfo file) => Modified == file.LastWriteTimeUtc && Bytes == file.Length;

        void Fill(ModelContent content)
        {
            Size = content.size;
            Triangles = content.CountTriangles();
            Surfaces = content.surfaces.Count;
        }
    }
}
