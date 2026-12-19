using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class AreaSettings
    {
        public Vector3 size = Vector3.one;
        public string[] tags = { Filters.TagFilter.AnyTag };
        [Range(0f, 10f)] public float cooldown = 1f;
    }
}
