using UnityEngine;

namespace VrBaseline.Experiences
{
    // mass matters only for objects with a body (grabbable, physical).
    public class PhysicsData
    {
        [InspectorName("Mass (kg)")]
        [Tooltip("Matters once the object can be grabbed or pushed.")]
        [Min(0.001f)] public float mass = 1f;
        [Tooltip("0 stays down, 1 jumps back to where it fell from.")]
        [Range(0f, 1f)] public float bounciness;
        [Tooltip("0 is ice.")]
        [Range(0f, 1f)] public float friction = 0.6f;
        [Tooltip("For nets and sand: whatever hits it bounces only as little as this does.")]
        public bool absorbs;
        [InspectorName("Eco mode")]
        [Tooltip("Rolling and spinning slow down gently until the object rests, instead of going on forever.")]
        public bool eco = true;
    }
}
