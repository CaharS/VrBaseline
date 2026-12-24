using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class JoystickSettings
    {
        [Tooltip("How far it leans to every side, in degrees.")]
        [Range(5f, 45f)] public float maxAngle = 25f;
        [Tooltip("Leaning less than this share of the way does nothing, so that pushing it one way does not also move it the other.")]
        [Range(0f, 0.5f)] public float deadZone = 0.15f;
        [Tooltip("On: springs back to the middle when let go. Off: stays where it was left.")]
        public bool returnsToMiddle = true;
        [Tooltip("The hand loses it when it is this far away, in metres.")]
        [Range(0.1f, 1f)] public float breakDistance = 0.3f;
    }
}
