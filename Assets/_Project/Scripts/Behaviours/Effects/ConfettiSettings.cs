using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class ConfettiSettings
    {
        [Tooltip("Bursts where it was triggered instead of here.")]
        public bool moveToTrigger;
        [Tooltip("How many pieces.")]
        [Range(10, 200)] public int count = 80;
        [Tooltip("How fast they fly, in metres per second.")]
        [Range(0.5f, 10f)] public float speed = 3.5f;
        [Tooltip("How big the pieces are. 1 is like paper; more can be seen from further away.")]
        [Range(0.5f, 10f)] public float size = 1f;
    }
}
