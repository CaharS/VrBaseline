namespace VrBaseline.Authoring
{
    public enum SettingKind
    {
        Toggle,
        Choice,
        // One of the three numbers of a vector as well.
        Number,
        Color,
        // Typed on the keyboard.
        Text,
        // Picked from the words that are in use elsewhere.
        Word,
        Tags,
        // The id of an object template.
        Template
    }
}
