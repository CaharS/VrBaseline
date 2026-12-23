using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class RemoteControlSettings
    {
        [Tooltip("Steers the nearest vehicle with this tag. Without one, the nearest of all.")]
        public string vehicleTag = "";
    }
}
