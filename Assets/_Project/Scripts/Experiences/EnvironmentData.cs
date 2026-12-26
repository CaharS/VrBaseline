using System;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Experiences
{
    // Sky, light and fog of an experience.
    [Serializable]
    public class EnvironmentData
    {
        [Tooltip("Daylight follows the height of the sun. A plain color does not.")]
        public SkyKind sky = SkyKind.Daylight;
        // The sky when it is a plain colour, and always the fog, so distant objects fade into it.
        [Tooltip("Of the plain sky, and always of the fog.")]
        [ColorUsage(false)] public Color skyColor = new Color32(0xB8, 0xC7, 0xD9, 0xFF);
        [Tooltip("The light that comes from everywhere. Dark for a night or a cave.")]
        [ColorUsage(false)] public Color ambientColor = new Color32(0x80, 0x87, 0x94, 0xFF);
        [ColorUsage(false)] public Color sunColor = Color.white;
        [Tooltip("0 switches it off.")]
        [Range(0f, 3f)] public float sunIntensity = 1.2f;
        [Tooltip("In degrees: 0 is on the horizon, 90 right above.")]
        [AxisNames("Sun Height", "Sun Direction")]
        [Step(5f)] public Vector3 sunRotation = new Vector3(50f, 330f, 0f);
        [Tooltip("Hides what is far away, in the color of the sky.")]
        public bool fog;
        [Tooltip("Up to here everything is clear, in metres.")]
        [Range(0f, 1000f)] public float fogStart = 50f;
        [Tooltip("From here on there is only fog, in metres.")]
        [Range(1f, 2000f)] public float fogEnd = 800f;
    }
}
