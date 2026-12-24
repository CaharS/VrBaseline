using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // Who this player is in the files they save, what they look like, how loud they like it and what stands in their room.
    // The id is random and says nothing about the person.
    public class PlayerProfile
    {
        public const string DefaultName = "Player";
        const string FileName = "profile.json";

        public string id = "";
        public string name = DefaultName;
        public BodyLook body = new BodyLook();
        public float volume = 1f;
        public RealRoom room = new RealRoom();

        string _path;

        public static PlayerProfile Load(string folder)
        {
            string path = Path.Combine(folder, FileName);
            try
            {
                if (File.Exists(path))
                {
                    var saved = ExperienceJson.Parse<PlayerProfile>(File.ReadAllText(path));
                    if (saved.id.Length > 0)
                    {
                        saved._path = path;
                        return saved;
                    }
                }
            }
            catch (Exception exception) when (exception is JsonException || exception is IOException)
            {
                Debug.LogWarning($"The player profile could not be read, a new one is made: {exception.Message}");
            }

            var profile = new PlayerProfile { id = Guid.NewGuid().ToString("N"), _path = path };
            Directory.CreateDirectory(folder);
            profile.Save();
            return profile;
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(_path, ExperienceJson.Write(this));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"The player profile could not be saved: {exception.Message}");
            }
        }
    }
}
