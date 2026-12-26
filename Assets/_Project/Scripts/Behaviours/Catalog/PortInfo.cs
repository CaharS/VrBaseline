namespace VrBaseline.Behaviours.Catalog
{
    // What a rule card can say about a port.
    public readonly struct PortInfo
    {
        public PortInfo(string name, string label, bool isInput, bool isEvent, bool brings, bool isSwitch = false, string wire = null)
        {
            Name = name;
            Label = label;
            IsInput = isInput;
            IsEvent = isEvent;
            Brings = brings;
            IsSwitch = isSwitch;
            LinkLabel = label ?? wire;
        }

        public string Name { get; }

        // Read after the name of its object: "is pressed". Null for wiring that no rule needs.
        public string Label { get; }

        public bool IsInput { get; }

        public bool IsEvent { get; }

        // Something else causes the event, such as a ball that comes in. Rules can ask what it was.
        public bool Brings { get; }

        // What links call a value. Some are of no use to rules and only have this one.
        public string LinkLabel { get; }

        // A value that is only ever 1 or 0, on or off.
        public bool IsSwitch { get; }
    }
}
