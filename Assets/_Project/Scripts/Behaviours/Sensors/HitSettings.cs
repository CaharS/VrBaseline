using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class HitSettings
    {
        [Tooltip("What it notices. \"player\" is a hand or the body.")]
        public string[] tags = { Filters.TagFilter.AnyTag };
        [Tooltip("Slower ones do not count, in metres per second.")]
        [Range(0f, 30f)] public float speed = 1f;
        [Tooltip("Seconds until it can notice the next one.")]
        [Range(0f, 10f)] public float cooldown = 0.2f;
    }
}
