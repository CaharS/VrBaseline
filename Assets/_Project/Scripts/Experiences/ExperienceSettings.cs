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
        // Off: no object slows down by itself, whatever its own eco setting says.
        public bool objectEco = true;

        // Fields missing from older files keep their defaults. Older files have enums as numbers, which still load.
        public static ExperienceSettings FromJson(string json)
        {
            var settings = ExperienceJson.Parse<ExperienceSettings>(json);
            settings.player ??= new PlayerSettings();
            settings.player.view ??= new ViewSettings();
            return settings;
        }

        public string ToJson() => ExperienceJson.Write(this);

        public ExperienceSettings Copy() => FromJson(ToJson());
    }
}
