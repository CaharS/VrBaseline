using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class ResourceSettings
    {
        [Tooltip("What it holds. Whatever uses it asks for the same kind.")]
        [Word(WordKind.Resource)] public string kind = "energy";
        [Tooltip("How much there is at first.")]
        public float amount = 100f;
        [Tooltip("It never holds less than this.")]
        public float min;
        [Tooltip("It never holds more than this.")]
        public float max = 100f;
        [Tooltip("What the display on it shows.")]
        public ResourceDisplay display = ResourceDisplay.Percent;
        [Tooltip("Changes by itself by this much each second.")]
        [Range(-100f, 100f)] public float flowPerSecond;
    }
}
