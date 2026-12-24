using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class WinchSettings : IScaledSettings
    {
        [Tooltip("The rope at its shortest, in metres.")]
        [Range(0.2f, 10f)] public float shortest = 1f;
        [Tooltip("The rope at its longest, in metres.")]
        [Range(0.5f, 60f)] public float longest = 15f;
        [Tooltip("How fast it lifts, in metres each second.")]
        [Range(0.1f, 5f)] public float speed = 1.2f;
        [Tooltip("Seconds it needs to get that fast, and to stop again.")]
        [Range(0f, 3f)] public float easeTime = 0.5f;
        [Tooltip("The objects it can lift. They need a weight of their own.")]
        public string[] tags = { "load" };
        [Tooltip("How near the hook has to be, in metres.")]
        [Range(0.2f, 3f)] public float reach = 0.9f;
        [Tooltip("How far below the hook something hangs, in metres.")]
        [Range(0f, 3f)] public float sling = 0.8f;
        [Tooltip("0: hangs still below the crane. 1: swings for a long time.")]
        [Range(0f, 1f)] public float swing = 0.4f;
        [Tooltip("A ring on the ground straight below the hook. It is green when something can be lifted.")]
        public bool ring = true;

        public void Scale(float factor)
        {
            shortest *= factor;
            longest *= factor;
            speed *= factor;
            reach *= factor;
            sling *= factor;
        }
    }
}
