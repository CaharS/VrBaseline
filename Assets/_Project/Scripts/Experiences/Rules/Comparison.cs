namespace VrBaseline.Experiences.Rules
{
    // Names are part of the format.
    public enum Comparison
    {
        AtLeast,
        AtMost,
        Above,
        Below,
        Is,
        IsNot,

        // For triggers: whenever it is another number than before.
        Changes,
    }
}
