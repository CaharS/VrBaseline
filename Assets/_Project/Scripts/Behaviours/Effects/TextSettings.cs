using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class TextSettings : IScaledSettings
    {
        // "#" stands for the number a link sends to it.
        public string text = "Text";
        // Line height and wrapping width in metres.
        [Range(0.01f, 2f)] public float size = 0.06f;
        [Range(0.1f, 20f)] public float width = 1f;
        public Color color = Color.white;
        public bool bold;

        public void Scale(float factor)
        {
            size *= factor;
            width *= factor;
        }
    }
}
