namespace VrBaseline.Experiences.Rules
{
    // Names are part of the format.
    public enum ActionKind
    {
        // Tells an object to do something, through one of its ports.
        Do,

        // Gives an object a number, through one of its ports.
        Set,

        // Changes a number of the game.
        Value,

        // What comes after it happens later.
        Wait,
        Show,
        Hide,

        // For good, when a spawner made it.
        Remove,
        Move,
        Push,
        Paint,

        // Back to where it started, also from being hidden.
        PutBack,
        Write,

        // The player comes back here from now on.
        Checkpoint,
        Vibrate,
        Finish,

        // What creeps in from the edges of the view, and a filter over all of it.
        Edges,
        Filter,
    }
}
