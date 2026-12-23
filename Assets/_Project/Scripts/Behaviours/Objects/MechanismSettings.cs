using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Objects
{
    // min, max and start are degrees for Rotate and metres for Slide, measured from the placed pose.
    [Serializable]
    public class MechanismSettings : IScaledSettings
    {
        [Tooltip("Rotate for doors and levers, Slide for drawers.")]
        public MechanismMotion motion = MechanismMotion.Rotate;
        [Tooltip("What it turns around or slides along.")]
        [Step(1f)] public Vector3 axis = Vector3.right;
        [Tooltip("As far as it goes one way: degrees, or metres when it slides.")]
        public float min = -45f;
        [Tooltip("As far as it goes the other way: degrees, or metres when it slides.")]
        public float max = 45f;
        [Tooltip("Where it stands at first.")]
        public float start;
        [Tooltip("On: springs back to the start when let go. Off: stays where it was left.")]
        public bool returnsToStart;
        [Tooltip("How often it goes all the way in one second when it moves by itself.")]
        [Range(0.1f, 20f)] public float moveSpeed = 3f;
        [Tooltip("The hand loses it when it is this far away, in metres.")]
        [Range(0.1f, 1f)] public float breakDistance = 0.4f;
        [Tooltip("Seconds it keeps moving with the speed of the hand that let it go. 0 stops at once.")]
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
