using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class MotorSettings
    {
        [Tooltip("How high it hums when it turns slowly.")]
        [Range(30f, 500f)] public float frequency = 110f;
        [Tooltip("How much higher it hums at full speed. At 1 it sounds twice as high.")]
        [Range(0f, 2f)] public float rise = 0.4f;
        [Tooltip("How loud it is.")]
        [Range(0f, 1f)] public float volume = 0.25f;
        [Tooltip("On: it runs from the start.")]
        public bool runningAtStart;
    }
}
