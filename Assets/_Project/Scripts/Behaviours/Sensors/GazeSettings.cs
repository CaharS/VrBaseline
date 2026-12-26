using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class GazeSettings
    {
        [Tooltip("How long the player has to look before it counts, in seconds.")]
        [Range(0f, 10f)] public float seconds = 0.5f;
        [Tooltip("From further away it does not count, in metres.")]
        [Range(0.5f, 100f)] public float range = 20f;
        [Tooltip("How far beside it still counts, in degrees.")]
        [Range(0f, 30f)] public float slack = 4f;
    }
}
