using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class ResetSettings
    {
        [Tooltip("What goes back to the start.")]
        public ResetTarget target = ResetTarget.Object;
    }
}
