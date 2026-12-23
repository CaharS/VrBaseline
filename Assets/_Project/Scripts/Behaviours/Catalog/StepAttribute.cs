using System;

namespace VrBaseline.Behaviours.Catalog
{
    // How much one press of + or - changes a number, where its size says nothing about that.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class StepAttribute : Attribute
    {
        public StepAttribute(float size) => Size = size;

        public float Size { get; }
    }
}
