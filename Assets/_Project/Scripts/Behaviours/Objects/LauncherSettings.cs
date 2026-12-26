using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class LauncherSettings
    {
        [Tooltip("What it throws.")]
        [TemplateId] public string projectile = "ball";
        [Tooltip("How many there are at most. The oldest one is thrown again.")]
        [Range(1, 8)] public int poolSize = 3;
        [Tooltip("Where they come down, seen from the player's head, in metres.")]
        public Vector3 targetOffset;
        [Tooltip("How far beside the target they may land, in metres.")]
        [Range(0f, 5f)] public float landingRadius = 0.7f;
        [Tooltip("How much the height of the throws differs.")]
        [Range(0f, 1f)] public float heightSpread = 0.15f;
        [Tooltip("Seconds the fastest throw is in the air.")]
        [Range(0.3f, 5f)] public float minFlightTime = 1.3f;
        [Tooltip("Seconds the slowest throw is in the air.")]
        [Range(0.3f, 5f)] public float maxFlightTime = 1.8f;
        [Tooltip("How much they spin at most.")]
        [Range(0f, 30f)] public float maxSpin = 6f;
        [Tooltip("Off: it only throws when it is told to.")]
        public bool autoFire = true;
        [Tooltip("Seconds between two throws.")]
        [Range(0.5f, 30f)] public float interval = 4f;
        [Tooltip("What falls this deep disappears, in metres.")]
        public float despawnHeight = -10f;
        [Tooltip("Draws the path before it is flown.")]
        public bool showTrajectory = true;
        [Tooltip("The drawn path ends at this height, in metres.")]
        public float trajectoryFloor;
    }
}
