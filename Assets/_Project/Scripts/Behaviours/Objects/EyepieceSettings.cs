using System;
using UnityEngine;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class EyepieceSettings
    {
        [Tooltip("What the world looks like through it.")]
        public ViewFilter filter;
        [Tooltip("How much the filter does.")]
        [Range(0f, 1f), Step(0.1f)] public float strength = 1f;
        [Tooltip("Above 1 it brings things closer, like binoculars.")]
        [Range(0.4f, 6f), Step(0.1f)] public float zoom = 1f;
        [Tooltip("Let go of at the eyes it stays there, like glasses.")]
        public bool wearable = true;
    }
}
