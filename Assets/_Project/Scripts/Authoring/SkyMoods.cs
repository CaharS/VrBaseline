using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // Skies to choose from, each with its light and its fog.
    public static class SkyMoods
    {
        public sealed class Mood
        {
            internal Mood(string name, string description, EnvironmentData look)
            {
                Name = name;
                Description = description;
                Look = look;
            }

            public string Name { get; }
            public string Description { get; }
            // Not to be changed.
            public EnvironmentData Look { get; }
        }

        public static readonly IReadOnlyList<Mood> All = new[]
        {
            new Mood("Day", "Blue sky and a high sun", new EnvironmentData()),
            new Mood("Morning", "A low sun and a little mist", New(SkyKind.Daylight, "#D8D3CB", "#8A857F", "#FFE0B8", 1f, 14f, 20f, 350f)),
            new Mood("Evening", "The sun is about to set", New(SkyKind.Daylight, "#C98F6E", "#6E6270", "#FF9C5C", 1f, 3f, 40f, 500f)),
            new Mood("Clouds", "Grey light from everywhere", New(SkyKind.Color, "#B4BBC2", "#9BA1A8", "#FFFFFF", 0.3f, 60f, 30f, 300f)),
            new Mood("Thick fog", "Nothing to see beyond a few steps", New(SkyKind.Color, "#A9B0B5", "#959BA0", "#FFFFFF", 0.2f, 60f, 2f, 22f)),
            new Mood("Night", "Blue moonlight. Lamps are worth it now", New(SkyKind.Color, "#0D1322", "#2B3348", "#AFC2F0", 0.3f, 45f, 30f, 250f)),
            new Mood("Dark", "Next to no light at all", New(SkyKind.Color, "#030406", "#101216", "#AFC2F0", 0f, 45f, 5f, 40f)),
            new Mood("Space", "Black sky, hard light, no fog", New(SkyKind.Color, "#020308", "#4A4F5C", "#FFFFFF", 1.4f, 35f)),
        };

        // Where the sun stands on the horizon is not part of the mood.
        public static void Apply(Mood mood, EnvironmentData environment)
        {
            EnvironmentData look = mood.Look;
            environment.sky = look.sky;
            environment.skyColor = look.skyColor;
            environment.ambientColor = look.ambientColor;
            environment.sunColor = look.sunColor;
            environment.sunIntensity = look.sunIntensity;
            environment.sunRotation.x = look.sunRotation.x;
            environment.fog = look.fog;
            environment.fogStart = look.fogStart;
            environment.fogEnd = look.fogEnd;
        }

        public static bool IsNow(Mood mood, EnvironmentData environment)
        {
            EnvironmentData changed = ExperienceJson.To<EnvironmentData>(ExperienceJson.From(environment));
            Apply(mood, changed);
            return Newtonsoft.Json.Linq.JToken.DeepEquals(ExperienceJson.From(changed), ExperienceJson.From(environment));
        }

        static EnvironmentData New(SkyKind sky, string skyColor, string ambient, string sun, float intensity, float height, float fogStart = 0f, float fogEnd = 0f)
        {
            var look = new EnvironmentData
            {
                sky = sky,
                skyColor = Parse(skyColor),
                ambientColor = Parse(ambient),
                sunColor = Parse(sun),
                sunIntensity = intensity,
                fog = fogEnd > 0f,
            };
            look.sunRotation.x = height;
            if (look.fog)
            {
                look.fogStart = fogStart;
                look.fogEnd = fogEnd;
            }
            return look;
        }

        static Color Parse(string html) => ColorUtility.TryParseHtmlString(html, out Color color) ? color : Color.white;
    }
}
