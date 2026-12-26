using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class EyesSettings
    {
        [Tooltip("What it watches out for. \"player\" is the player's head.")]
        public string[] tags = { Pressable.PlayerTag };
        [Tooltip("How much it sees from side to side, in degrees. It looks along its blue arrow.")]
        [Range(5f, 360f)] public float angle = 90f;
        [Tooltip("How far it sees, in metres.")]
        [Range(0.5f, 100f)] public float range = 10f;
        [Tooltip("How long it has to see something before it counts, in seconds.")]
        [Range(0f, 10f)] public float seconds;
        [Tooltip("Off: walls and other things are in the way.")]
        public bool throughWalls;
    }
}
