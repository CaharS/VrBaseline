using System;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace VrBaseline.Experiences
{
    // Files shipped with the app are read-only and need a request on Android; the player's files are plain files.
    public static class ContentFiles
    {
        public const string PlatformTemplates = "Templates/platform.json";
        // Furniture, nature, food and weapons put together from the plain shapes.
        public const string ThingTemplates = "Templates/things.json";
        public const string PersonalTemplates = "Templates/personal.json";
        public const string BuiltInIndex = "Experiences/index.json";

        public static string ExperienceFile(string name) => "Experiences/" + name + ".json";

        public static string CoverFile(string name) => "Experiences/" + name + ".jpg";

        // Where the player's .vrb files live. On Windows somewhere easy to find, because sharing is done by hand.
        public static string LibraryFolder => Path.Combine(PlayerFolder, "Experiences");

        // And their own models, for every experience.
        public static string ModelsFolder => Path.Combine(PlayerFolder, "Models");

        static string PlayerFolder
        {
            get
            {
                bool windows = Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;
                return windows
                    ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "VrBaseline")
                    : Application.persistentDataPath;
            }
        }

        // Null when the file does not exist.
        public static async Awaitable<string> ReadBuiltIn(string relativePath)
        {
            byte[] content = await ReadBuiltInBytes(relativePath);
            if (content == null)
                return null;
            using var reader = new StreamReader(new MemoryStream(content));
            return reader.ReadToEnd();
        }

        // Null when the file does not exist.
        public static async Awaitable<byte[]> ReadBuiltInBytes(string relativePath)
        {
            string path = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!path.Contains("://"))
                return File.Exists(path) ? File.ReadAllBytes(path) : null;

            using UnityWebRequest request = UnityWebRequest.Get(path);
            await request.SendWebRequest();
            return request.result == UnityWebRequest.Result.Success ? request.downloadHandler.data : null;
        }

        public static string ReadPersonal(string relativePath)
        {
            string path = PersonalPath(relativePath);
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }

        // For a file that cannot be read: out of the way, but not lost.
        public static void SetAside(string relativePath)
        {
            string path = PersonalPath(relativePath);
            File.Move(path, path + "." + DateTime.Now.ToString("yyyyMMddHHmmss") + ".old");
        }

        // Written beside the old file first, so a crash while saving cannot lose it.
        public static void WritePersonal(string relativePath, string text)
        {
            string path = PersonalPath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path) ?? throw new ArgumentException(relativePath));
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, text);
            if (File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }

        static string PersonalPath(string relativePath) => Path.Combine(Application.persistentDataPath, relativePath);
    }
}
