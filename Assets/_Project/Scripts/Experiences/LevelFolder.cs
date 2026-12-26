using System;
using System.Collections.Generic;
using System.IO;
using VrBaseline.Experiences.Models;

namespace VrBaseline.Experiences
{
    // An experience whose files lie open in a folder of its own, to be changed with other programs. The same files as
    // in a .vrb, but only experience.json has to be there. What else is in the folder is never touched.
    static class LevelFolder
    {
        public static bool IsLevel(string folder) => File.Exists(Path.Combine(folder, VrbFile.ExperienceEntry));

        public static DateTime ModifiedAt(string folder) => File.GetLastWriteTimeUtc(Path.Combine(folder, VrbFile.ExperienceEntry));

        // usual: for a folder that was made by hand.
        public static ExperiencePackage ReadHeader(string folder, ExperienceManifest usual)
        {
            string manifest = Path.Combine(folder, VrbFile.ManifestEntry);
            string cover = Path.Combine(folder, VrbFile.CoverEntry);
            return Checked(() => new ExperiencePackage
            {
                manifest = File.Exists(manifest) ? VrbFile.ReadManifest(File.ReadAllBytes(manifest)) : usual,
                cover = File.Exists(cover) && new FileInfo(cover).Length <= VrbFile.MaxCoverBytes ? File.ReadAllBytes(cover) : null,
            });
        }

        public static ExperiencePackage Read(string folder, ExperienceManifest usual)
        {
            ExperiencePackage package = ReadHeader(folder, usual);
            return Checked(() =>
            {
                package.data = VrbFile.ReadData(File.ReadAllBytes(Path.Combine(folder, VrbFile.ExperienceEntry)));
                var models = new Dictionary<string, byte[]>();
                string place = Path.Combine(folder, VrbFile.ModelsFolder);
                if (Directory.Exists(place))
                {
                    foreach (string path in Directory.GetFiles(place, "*" + GlbFile.Extension))
                    {
                        if (new FileInfo(path).Length <= GlbFile.MaxBytes)
                            models[Path.GetFileNameWithoutExtension(path)] = File.ReadAllBytes(path);
                        VrbFile.CheckModels(models);
                    }
                }
                VrbFile.TakeModels(package, models);
                return package;
            });
        }

        public static void Write(string folder, ExperiencePackage package)
        {
            Directory.CreateDirectory(Path.Combine(folder, VrbFile.ModelsFolder));
            foreach ((string name, byte[] content) in VrbFile.Compose(package, (name, content) => IsFree(Path.Combine(folder, name), content)))
            {
                string path = Path.Combine(folder, name);
                if (name.StartsWith(VrbFile.ModelsFolder, StringComparison.Ordinal) && File.Exists(path) && IsFree(path, content))
                    continue;
                // Written beside the old one first, so a crash while saving cannot lose it.
                string temporary = path + ".tmp";
                File.WriteAllBytes(temporary, content);
                if (File.Exists(path))
                    File.Replace(temporary, path, null);
                else
                    File.Move(temporary, path);
            }
        }

        // Another model of that name may be there on purpose.
        static bool IsFree(string path, byte[] content) =>
            !File.Exists(path) || new FileInfo(path).Length == content.Length && File.ReadAllBytes(path).AsSpan().SequenceEqual(content);

        // By hand, much more can go wrong than in a file of the game.
        static T Checked<T>(Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception exception) when (!(exception is NotSupportedException) && !(exception is IOException)
                                              && !(exception is UnauthorizedAccessException) && !(exception is InvalidDataException))
            {
                throw new InvalidDataException("A file in this folder cannot be read: " + exception.Message, exception);
            }
        }
    }
}
