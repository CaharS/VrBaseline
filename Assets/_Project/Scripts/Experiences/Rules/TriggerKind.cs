namespace VrBaseline.Experiences.Rules
{
    // Names are part of the format.
    public enum TriggerKind
    {
        // Something happens to an object: it is pressed, something comes in.
        Event,

        // The experience begins.
        Start,

        // Again and again after a number of seconds.
        Every,

        // A number gets to where the comparison is true.
        Value,

        // A number is another one than before.
        Change,
    }
}
