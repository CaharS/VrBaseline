using System;
using UnityEngine;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class PressableSettings : IScaledSettings
    {
        public PressMode mode = PressMode.Momentary;
        // Footprint (x, z) and travel (y) of the cap.
        public Vector3 size = new Vector3(0.08f, 0.02f, 0.08f);
        // Hands and the player's body count as "player".
        public string[] tags = { TagFilter.AnyTag };
        // Objects together must weigh this much. The player always counts.
        [Range(0f, 100f)] public float minKg;
        // Off: a hand only presses it while it is solid.
        public bool ghostHands = true;

        public void Scale(float factor) => size *= factor;
    }
}
