using UnityEngine;

namespace VrBaseline.Experiences.Models
{
    // How one part of a model looks. Equal ones are drawn together.
    public struct ModelSurface
    {
        public enum Kind
        {
            Opaque,
            // Holes where the picture is see-through.
            Cutout,
            SeeThrough,
            // Brings its own light in the picture.
            Unlit,
        }

        // Without a picture of its own its colours are in the palette of the model.
        public const int Palette = -1;

        public Kind kind;
        public int picture;
        public Color color;
        public float cutoff;
        public bool twoSided;
        public bool clamps;
        // Large pixels stay sharp.
        public bool isPixelated;
        // Black for none. Its picture is Palette for a single colour.
        public Color glow;
        public int glowPicture;
    }
}
