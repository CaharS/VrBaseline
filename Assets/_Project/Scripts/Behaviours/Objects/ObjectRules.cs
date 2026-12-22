using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    // The experience's rules for physical objects. Objects read them when they appear, so ones spawned
    // later follow the same rules as those present when the settings were applied.
    public static class ObjectRules
    {
        public static bool Simulate { get; private set; } = true;
        public static bool Gravity { get; private set; } = true;
        public static bool Weight { get; private set; } = true;
        public static float OneHandLiftKg { get; private set; } = 12f;
        public static bool Eco { get; private set; } = true;

        public static event Action Changed;

        public static void Set(bool simulate, bool gravity, bool weight, float oneHandLiftKg, bool eco)
        {
            Simulate = simulate;
            Gravity = gravity;
            Weight = weight;
            OneHandLiftKg = oneHandLiftKg;
            Eco = eco;
            Changed?.Invoke();
        }

        // Keeps Play mode clean when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRules()
        {
            Changed = null;
            Set(true, true, true, 12f, true);
        }
    }
}
