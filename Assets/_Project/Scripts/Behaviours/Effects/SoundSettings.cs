using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class SoundSettings
    {
        [Tooltip("How high it sounds.")]
        [Range(50f, 4000f)] public float frequency = 660f;
        [Tooltip("In seconds.")]
        [Range(0.02f, 2f)] public float duration = 0.15f;
        [Tooltip("How loud it is.")]
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("From a clear tone at 0 to a hiss at 1.")]
        [Range(0f, 1f)] public float noise;
    }
}
