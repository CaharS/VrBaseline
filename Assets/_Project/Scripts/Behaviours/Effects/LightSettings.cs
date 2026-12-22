using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class LightSettings : IScaledSettings
    {
        public Color color = new Color(1f, 0.95f, 0.8f);
        // 0 = only the lamp itself glows, no real light.
        [Range(0f, 20f)] public float brightness = 3f;
        [Range(0.5f, 30f)] public float range = 10f;
        // 0 = shines in every direction.
        [Range(0f, 170f)] public float spotAngle = 50f;

        public void Scale(float factor) => range *= factor;
    }
}
