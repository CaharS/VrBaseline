using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Experiences
{
    // Ends are written "part/subpart:behaviour.port"; the part path is relative to the object holding the
    // link and empty for that object itself, e.g. "wheel:mechanism.value" to ":vehicle.turn".
    public class LinkData
    {
        public string from = "";
        public string to = "";
        public bool enabled = true;
        // Applied to values only.
        [Tooltip("How much of it arrives. Below 0 it goes the other way.")]
        [InspectorName("Times")] [Step(0.1f)] public float scale = 1f;
        [Tooltip("What is always there on top of it.")]
        [InspectorName("Plus")] [Step(0.1f)] public float offset;
    }
}
