using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class AreaSettings : IScaledSettings
    {
        [Tooltip("In metres.")]
        public Vector3 size = Vector3.one;
        [Tooltip("What it notices: objects with these tags. \"player\" is a hand or the body.")]
        public string[] tags = { Filters.TagFilter.AnyTag };
        [Tooltip("Seconds until it can notice something again.")]
        [Range(0f, 10f)] public float cooldown = 1f;
        [Tooltip("An object in someone's hand or on a hook counts only once it is let go inside.")]
        public bool ignoreHeld;

        public void Scale(float factor) => size *= factor;
    }
}
