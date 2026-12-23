using UnityEngine;

namespace VrBaseline.Player
{
    // The colour of a point of the body mesh: a shade of one of the player's colours, or simply a colour.
    internal readonly struct BodyPaint
    {
        public readonly BodyColor Of;
        public readonly Color Shade;

        public BodyPaint(BodyColor of, float shade = 1f)
        {
            Of = of;
            Shade = new Color(shade, shade, shade);
        }

        BodyPaint(Color color)
        {
            Of = BodyColor.Fixed;
            Shade = color;
        }

        public static implicit operator BodyPaint(Color color) => new BodyPaint(color);

        public bool Matches(BodyPaint other) => Of == other.Of && Shade == other.Shade;
    }
}
