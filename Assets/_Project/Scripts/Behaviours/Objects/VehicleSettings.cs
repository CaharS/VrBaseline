using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class VehicleSettings
    {
        [Range(0f, 20f)] public float speed = 4f;
        [Range(0f, 10f)] public float liftSpeed = 2f;
        [Range(0f, 180f)] public float turnSpeed = 45f;
        // Seconds from standing still to full speed, and back when the controls are let go.
        [Range(0f, 5f)] public float easeTime = 1f;
        [Range(0f, 5f)] public float brakeTime = 0.4f;
        // This share of each control's travel around its middle does nothing, so standing still is easy to find.
        [Range(0f, 0.5f)] public float deadZone = 0.12f;
    }
}
