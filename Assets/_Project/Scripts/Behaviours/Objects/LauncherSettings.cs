using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class LauncherSettings
    {
        [TemplateId] public string projectile = "ball";
        [Range(1, 8)] public int poolSize = 3;
        public Vector3 targetOffset;
        [Range(0f, 5f)] public float landingRadius = 0.7f;
        [Range(0f, 1f)] public float heightSpread = 0.15f;
        [Range(0.3f, 5f)] public float minFlightTime = 1.3f;
        [Range(0.3f, 5f)] public float maxFlightTime = 1.8f;
        [Range(0f, 30f)] public float maxSpin = 6f;
        public bool autoFire = true;
        [Range(0.5f, 30f)] public float interval = 4f;
        public float despawnHeight = -10f;
        public bool showTrajectory = true;
        public float trajectoryFloor;
    }
}
