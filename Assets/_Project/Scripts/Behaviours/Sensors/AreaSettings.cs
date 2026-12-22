using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class AreaSettings : IScaledSettings
    {
        public Vector3 size = Vector3.one;
        public string[] tags = { Filters.TagFilter.AnyTag };
        [Range(0f, 10f)] public float cooldown = 1f;
        // An object in someone's hand counts only once it is let go inside.
        public bool ignoreHeld;

        public void Scale(float factor) => size *= factor;
    }
}
