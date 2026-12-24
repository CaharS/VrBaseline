using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Objects
{
    // min and max are degrees for Rotate and metres for Slide, measured from the placed pose.
    [Serializable]
    public class MoverSettings : IScaledSettings
    {
        [Tooltip("Rotate for cranes and turntables, Slide for lifts and gates.")]
        public MechanismMotion motion = MechanismMotion.Rotate;
        [Tooltip("What it turns around or slides along.")]
        [Step(1f)] public Vector3 axis = Vector3.up;
        [Tooltip("Turns round and round without an end. Only when it rotates.")]
        public bool endless;
        [Tooltip("As far as it goes one way: degrees, or metres when it slides.")]
        public float min;
        [Tooltip("As far as it goes the other way: degrees, or metres when it slides.")]
        public float max = 90f;
        [Tooltip("At its fastest: degrees, or metres when it slides, each second.")]
        [Min(0f)] public float speed = 20f;
        [Tooltip("Seconds it needs to get that fast, and to stop again.")]
        [Range(0f, 5f)] public float easeTime = 1f;
        [Tooltip("Goes back by itself from both ends, like a tram. Not when it has none.")]
        public bool returns;
        [Tooltip("Seconds it waits at an end before that.")]
        [Range(0f, 60f)] public float wait = 8f;
        [Tooltip("How fast it goes before anything tells it: 1 is full speed, -1 full speed the other way.")]
        [Range(-1f, 1f)] public float atStart;

        public void Scale(float factor)
        {
            // Angles stay what they are.
            if (motion != MechanismMotion.Slide)
                return;
            min *= factor;
            max *= factor;
            speed *= factor;
        }
    }
}
