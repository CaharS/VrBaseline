using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class VehicleBodySettings : IScaledSettings
    {
        [Tooltip("How big the player is as this vehicle. At 0.25 everything looks four times as large.")]
        [Range(0.05f, 1f)] public float playerSize = 0.25f;
        [Tooltip("How high its eyes are above its bottom, in metres.")]
        [Range(0f, 2f)] public float eyeHeight = 0.12f;
        [Tooltip("The room it takes, in metres. Nothing comes closer to the eyes than this.")]
        public Vector3 room = new Vector3(0.4f, 0.22f, 0.4f);
        [Tooltip("The view is a camera on the vehicle: it turns and leans along. The player's head can look around but not move.")]
        public bool fixedCamera;
        [Tooltip("How far it leans into turns and speed, in degrees.")]
        [Range(0f, 45f)] public float lean;
        [Tooltip("A fixed camera hangs from a gimbal: it stays level and turns softly, and only the vehicle leans.")]
        public bool gimbal;
        [Tooltip("From how far away the player can become it, in metres. With a remote control nearby only that one works.")]
        [Range(0.3f, 3f)] public float enterRadius = 1f;

        public void Scale(float factor)
        {
            playerSize *= factor;
            eyeHeight *= factor;
            room *= factor;
        }
    }
}
