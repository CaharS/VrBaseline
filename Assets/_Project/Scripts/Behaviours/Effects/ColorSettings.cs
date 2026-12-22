using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    // Colours at the values 0, 0.5 and 1.
    [Serializable]
    public class ColorSettings
    {
        public Color low = new Color(0.78f, 0.22f, 0.18f);
        public Color middle = new Color(0.9f, 0.66f, 0.15f);
        public Color high = new Color(0.25f, 0.65f, 0.35f);
    }
}
