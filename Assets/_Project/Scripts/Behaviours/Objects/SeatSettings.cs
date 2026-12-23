using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    // The seat's origin is on the floor below it; forward is where the player looks.
    [Serializable]
    public class SeatSettings
    {
        [Tooltip("From how far away it can be sat on, in metres.")]
        [Range(0.3f, 3f)] public float enterRadius = 1f;
        [Tooltip("How high the eyes are above the floor when sitting, in metres.")]
        [Range(0.5f, 2f)] public float eyeHeight = 1.2f;
        [Tooltip("How far the head may lean out, in metres.")]
        public Vector3 slideLimit = new Vector3(0.5f, 0.2f, 0.5f);
        [Tooltip("Where the player stands after getting up, seen from the seat, in metres.")]
        public Vector3 exitOffset = new Vector3(-1f, 0f, 0f);
    }
}
