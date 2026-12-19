namespace VrBaseline.Behaviours.Objects
{
    public enum ConverterInput
    {
        // Runs whenever there is room for its output, or once per "start" event when it has no resource output.
        None,
        // An object arriving through the "insert" event.
        Object,
        Resource,
    }
}
