using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Sensors
{
    [Serializable]
    public class RealThingSettings
    {
        [Tooltip("What has to be touched. The player adds these in the hub.")]
        public RealThingChoice what = RealThingChoice.Anything;
    }
}
