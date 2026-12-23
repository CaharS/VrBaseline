using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class WindSettings
    {
        [Tooltip("How loud it is.")]
        [Range(0f, 1f)] public float volume = 0.4f;
        [Tooltip("Seconds between two gusts.")]
        [Range(0.5f, 10f)] public float gustInterval = 3f;
    }
}
