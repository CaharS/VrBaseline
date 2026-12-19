using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class SoundSettings
    {
        [Range(50f, 4000f)] public float frequency = 660f;
        [Range(0.02f, 2f)] public float duration = 0.15f;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Range(0f, 1f)] public float noise;
    }
}
