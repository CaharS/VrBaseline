using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class ResourceSettings
    {
        // Which consumers and converters can use it: "battery", "ammo", "fuel"...
        public string kind = "energy";
        public float amount = 100f;
        public float min;
        public float max = 100f;
        public ResourceDisplay display = ResourceDisplay.Percent;
        // Changes on its own by this much each second: negative counts down, positive counts up.
        [Range(-100f, 100f)] public float flowPerSecond;
    }
}
