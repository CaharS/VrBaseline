using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    // The seat's origin is on the floor below it; forward is where the player looks.
    [Serializable]
    public class SeatSettings
    {
        [Range(0.3f, 3f)] public float enterRadius = 1f;
        [Range(0.5f, 2f)] public float eyeHeight = 1.2f;
        public Vector3 slideLimit = new Vector3(0.5f, 0.2f, 0.5f);
        public Vector3 exitOffset = new Vector3(-1f, 0f, 0f);
    }
}
