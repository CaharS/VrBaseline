namespace VrBaseline.Experiences
{
    // Ends are written "part/subpart:behaviour.port"; the part path is relative to the object holding the
    // link and empty for that object itself, e.g. "wheel:mechanism.value" to ":vehicle.turn".
    public class LinkData
    {
        public string from = "";
        public string to = "";
        public bool enabled = true;
        // Applied to values only.
        public float scale = 1f;
        public float offset;
    }
}
