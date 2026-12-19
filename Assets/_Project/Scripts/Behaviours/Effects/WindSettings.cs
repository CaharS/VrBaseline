using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class WindSettings
    {
        [Range(0f, 1f)] public float volume = 0.4f;
        [Range(0.5f, 10f)] public float gustInterval = 3f;
    }
}
