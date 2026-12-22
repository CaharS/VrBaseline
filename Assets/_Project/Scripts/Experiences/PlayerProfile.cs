using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace VrBaseline.Experiences
{
    // Who this player is in the files they save. The id is random and says nothing about the person.
    public class PlayerProfile
    {
        public const string DefaultName = "Player";
        const string FileName = "profile.json";

        public string id = "";
        public string name = DefaultName;

        public static PlayerProfile Load(string folder)
        {
            string path = Path.Combine(folder, FileName);
            try
            {
                if (File.Exists(path))
                {
                    var saved = ExperienceJson.Parse<PlayerProfile>(File.ReadAllText(path));
                    if (saved.id.Length > 0)
                        return saved;
                }
            }
            catch (Exception exception) when (exception is JsonException || exception is IOException)
            {
                Debug.LogWarning($"The player profile could not be read, a new one is made: {exception.Message}");
            }

            var profile = new PlayerProfile { id = Guid.NewGuid().ToString("N") };
            Directory.CreateDirectory(folder);
            File.WriteAllText(path, ExperienceJson.Write(profile));
            return profile;
        }
    }
}
