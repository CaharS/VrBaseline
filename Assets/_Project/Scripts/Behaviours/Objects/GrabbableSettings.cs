using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class GrabbableSettings : IScaledSettings
    {
        [Tooltip("Physical bumps into things and feels its weight. Kinematic goes through them.")]
        public GrabStyle style = GrabStyle.Physical;
        [Tooltip("On: always held at the grip position, like a handle. Off: held where it was grabbed.")]
        public bool fixedGrip;
        [Tooltip("Where the hand holds it, seen from the object, in metres.")]
        [Step(0.01f)] public Vector3 gripPosition;
        [Tooltip("How the hand holds it, in degrees.")]
        [Step(5f)] public Vector3 gripRotation;
        [Tooltip("Off: it just drops when it is let go.")]
        public bool throwable = true;
        [Tooltip("Checked more often, so that a thrown ball does not fly through walls.")]
        public bool fast;
        [Tooltip("Seconds of hand movement that decide how fast it is thrown.")]
        [Range(0.05f, 1f)] public float throwSmoothing = 0.25f;
        [Tooltip("Too heavy for one hand, it slips after being lifted this high, in metres.")]
        [Range(0.05f, 1f)] public float slipHeight = 0.25f;

        public void Scale(float factor) => gripPosition *= factor;
    }
}
