namespace VrBaseline.Experiences.Rules
{
    // Names are part of the format.
    public enum ValueChange
    {
        Add,
        SetTo,

        // By this much every second, until it is stopped or down at 0.
        CountUp,
        CountDown,
        Stop,
    }
}
