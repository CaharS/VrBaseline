using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class TextSettings : IScaledSettings
    {
        [Tooltip("A # stands for the number it is told to show.")]
        public string text = "Text";
        [Tooltip("Height of a line, in metres.")]
        [Range(0.01f, 2f)] public float size = 0.06f;
        [Tooltip("Longer lines are broken, in metres.")]
        [Range(0.1f, 20f)] public float width = 1f;
        [Tooltip("Of the letters.")]
        public Color color = Color.white;
        [Tooltip("Thicker letters.")]
        public bool bold;

        public void Scale(float factor)
        {
            size *= factor;
            width *= factor;
        }
    }
}
