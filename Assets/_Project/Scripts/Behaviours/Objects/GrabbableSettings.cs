using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class GrabbableSettings : IScaledSettings
    {
        public GrabStyle style = GrabStyle.Physical;
        // Off: held where it was grabbed. On: always held at gripPosition / gripRotation, like a handle.
        public bool fixedGrip;
        public Vector3 gripPosition;
        public Vector3 gripRotation;
        public bool throwable = true;
        public bool fast;
        [Range(0.05f, 1f)] public float throwSmoothing = 0.25f;
        [Range(0.05f, 1f)] public float slipHeight = 0.25f;

        public void Scale(float factor) => gripPosition *= factor;
    }
}
