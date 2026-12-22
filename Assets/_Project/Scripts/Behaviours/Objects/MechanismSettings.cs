using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // min, max and start are degrees for Rotate and metres for Slide, measured from the placed pose.
    [Serializable]
    public class MechanismSettings : IScaledSettings
    {
        public MechanismMotion motion = MechanismMotion.Rotate;
        public Vector3 axis = Vector3.right;
        public float min = -45f;
        public float max = 45f;
        public float start;
        // On: springs back to start when released. Off: stays where it was left.
        public bool returnsToStart;
        // Full travels per second when springing back or driven by a link.
        [Range(0.1f, 20f)] public float moveSpeed = 3f;
        [Range(0.1f, 1f)] public float breakDistance = 0.4f;
        // Seconds it keeps moving with the speed of the hand that let it go. 0 = stops at once.
        [Range(0f, 5f)] public float glide;

        public void Scale(float factor)
        {
            // Angles stay what they are.
            if (motion != MechanismMotion.Slide)
                return;
            min *= factor;
            max *= factor;
            start *= factor;
        }
    }
}
