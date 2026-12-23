using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class VehicleSettings
    {
        [Tooltip("In metres per second.")]
        [Range(0f, 20f)] public float speed = 4f;
        [Tooltip("Up and down, in metres per second.")]
        [Range(0f, 10f)] public float liftSpeed = 2f;
        [Tooltip("In degrees per second.")]
        [Range(0f, 180f)] public float turnSpeed = 45f;
        [Tooltip("Seconds from standing still to full speed, and back when the controls are let go.")]
        [Range(0f, 5f)] public float easeTime = 1f;
        [Tooltip("Seconds from flying straight to turning as fast as it can.")]
        [Range(0f, 5f)] public float turnTime = 1f;
        [Tooltip("How much it goes on the old way while it turns. 0 follows its nose, 1 slides on like a drone.")]
        [Range(0f, 1f)] public float drift;
        [Tooltip("Seconds the brake needs from full speed.")]
        [Range(0f, 5f)] public float brakeTime = 0.4f;
        [Tooltip("This share of each control's travel around its middle does nothing, so standing still is easy to find.")]
        [Range(0f, 0.5f)] public float deadZone = 0.12f;
    }
}
