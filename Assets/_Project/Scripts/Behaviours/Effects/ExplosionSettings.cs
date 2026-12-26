using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class ExplosionSettings : IScaledSettings
    {
        [Tooltip("How far it reaches, in metres.")]
        [Range(0.5f, 20f)] public float radius = 4f;
        [Tooltip("How fast something light is pushed away right beside it, in metres per second.")]
        [Range(0f, 30f)] public float strength = 9f;
        [Tooltip("How many objects it pushes at most, the nearest first.")]
        [Range(1, 64)] public int most = 32;
        [Tooltip("The object itself is gone afterwards.")]
        public bool vanish = true;
        [Tooltip("How loud it is.")]
        [Range(0f, 1f)] public float volume = 0.8f;

        public void Scale(float factor) => radius *= factor;
    }
}
