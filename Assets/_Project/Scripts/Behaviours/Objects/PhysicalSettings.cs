using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class PhysicalSettings
    {
        [Tooltip("Checked more often, so that a bullet does not fly through walls.")]
        public bool fast;
    }
}
