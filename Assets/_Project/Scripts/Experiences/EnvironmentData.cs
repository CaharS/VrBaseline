using System;
using UnityEngine;

namespace VrBaseline.Experiences
{
    // Sky, light and fog of an experience.
    [Serializable]
    public class EnvironmentData
    {
        public SkyKind sky = SkyKind.Daylight;
        // The sky when it is a plain colour, and always the fog, so distant objects fade into it.
        public Color skyColor = new Color32(0xB8, 0xC7, 0xD9, 0xFF);
        public Color ambientColor = new Color32(0x80, 0x87, 0x94, 0xFF);
        public Color sunColor = Color.white;
        [Range(0f, 3f)] public float sunIntensity = 1.2f;
        public Vector3 sunRotation = new Vector3(50f, 330f, 0f);
        public bool fog;
        [Range(0f, 1000f)] public float fogStart = 50f;
        [Range(1f, 2000f)] public float fogEnd = 800f;
    }
}
