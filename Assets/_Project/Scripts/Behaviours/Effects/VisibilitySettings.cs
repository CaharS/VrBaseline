using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class VisibilitySettings
    {
        [Tooltip("Off: it is hidden until it is told to show itself.")]
        public bool visibleAtStart = true;
    }
}
