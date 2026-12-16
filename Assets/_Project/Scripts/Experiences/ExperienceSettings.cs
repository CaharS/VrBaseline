using System;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    [Serializable]
    public class ExperienceSettings
    {
        public PlayerSettings player = new PlayerSettings();
        public bool objectPhysics = true;
        public bool objectGravity = true;
        public bool objectWeight = true;
        [Range(1f, 50f)] public float oneHandLiftKg = 12f;

        // Overwrites a default instance so fields missing from older files keep their defaults.
        public static ExperienceSettings FromJson(string json)
        {
            var settings = new ExperienceSettings();
            if (!string.IsNullOrWhiteSpace(json))
                JsonUtility.FromJsonOverwrite(json, settings);
            settings.player ??= new PlayerSettings();
            return settings;
        }

        public string ToJson() => JsonUtility.ToJson(this);
    }
}
