using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class SocketSettings
    {
        public string[] acceptTags = { TagFilter.AnyTag };
        [Range(0.02f, 1f)] public float radius = 0.08f;
        public bool locked;
        public bool pullResistance;
        [Range(0f, 50f)] public float holdKg = 8f;
        public bool slipWhenTooWeak = true;
        public bool keepPlacedPose;
        // Optional: an object of this template is already in the socket at the start.
        [TemplateId] public string startWith = "";
    }
}
