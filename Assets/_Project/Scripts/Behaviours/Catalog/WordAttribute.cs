using System;

namespace VrBaseline.Behaviours.Catalog
{
    // Marks a string that only means something when it is written the same way elsewhere, so it is picked
    // from a list instead of typed.
    [AttributeUsage(AttributeTargets.Field)]
    public sealed class WordAttribute : Attribute
    {
        public WordAttribute(WordKind kind) => Kind = kind;

        public WordKind Kind { get; }
    }
}
