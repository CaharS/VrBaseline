using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class CarSettings : IScaledSettings
    {
        [Tooltip("In metres per second.")]
        [Range(0f, 20f)] public float speed = 1.4f;
        [Tooltip("The most it turns, in degrees per second.")]
        [Range(0f, 360f)] public float turnSpeed = 120f;
        [Tooltip("Seconds from standing still to full speed, and back when the controls are let go.")]
        [Range(0f, 5f)] public float easeTime = 0.9f;
        [Tooltip("Seconds the brake needs from full speed.")]
        [Range(0f, 5f)] public float brakeTime = 0.35f;
        [Tooltip("The box that bumps into things, in metres: as wide as the wheels.")]
        public Vector3 size = new Vector3(0.1f, 0.036f, 0.2f);
        [Tooltip("In metres.")]
        [Range(0.005f, 1f)] public float wheelRadius = 0.022f;
        [Tooltip("How far the wheels give way up and down, in metres.")]
        [Range(0.002f, 0.5f)] public float springs = 0.014f;
        [Tooltip("After a fall deeper than this, in metres, it is back where it fell from. 0: it stays below.")]
        [Range(0f, 20f)] public float returnAfterFall = 0.4f;
        [Tooltip("This share of each control's travel around its middle does nothing.")]
        [Range(0f, 0.5f)] public float deadZone = 0.12f;

        public void Scale(float factor)
        {
            size *= factor;
            wheelRadius *= factor;
            springs *= factor;
        }
    }
}
