using System;
using UnityEngine;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class PressableSettings : IScaledSettings
    {
        [Tooltip("Momentary is on while it is down. Toggle switches with every press.")]
        public PressMode mode = PressMode.Momentary;
        [Tooltip("How large the cap is (x, z) and how far it goes down (y), in metres.")]
        [Step(0.01f)] public Vector3 size = new Vector3(0.08f, 0.02f, 0.08f);
        [Tooltip("What can press it. Hands and the player's body count as player.")]
        public string[] tags = { TagFilter.AnyTag };
        [Tooltip("Objects together must weigh this much. The player always counts.")]
        [Range(0f, 100f)] public float minKg;
        [Tooltip("Off: a hand only presses it while it is solid.")]
        public bool ghostHands = true;

        public void Scale(float factor) => size *= factor;
    }
}
