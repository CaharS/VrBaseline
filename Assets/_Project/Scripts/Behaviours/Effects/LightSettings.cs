using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class LightSettings : IScaledSettings
    {
        [Tooltip("Of the lamp and its light.")]
        [ColorUsage(false)] public Color color = new Color(1f, 0.95f, 0.8f);
        [Tooltip("0: only the lamp itself glows and gives no light.")]
        [Range(0f, 20f)] public float brightness = 3f;
        [Tooltip("How far the light reaches, in metres.")]
        [Range(0.5f, 30f)] public float range = 10f;
        [Tooltip("In degrees. 0 shines in every direction.")]
        [Range(0f, 170f)] public float spotAngle = 50f;

        public void Scale(float factor) => range *= factor;
    }
}
