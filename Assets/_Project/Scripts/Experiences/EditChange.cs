using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences
{
    // One value before and after an edit. Null means it was not there.
    public readonly struct EditChange
    {
        public EditChange(EditTarget target, string key, JObject before, JObject after)
        {
            Target = target;
            Key = key;
            Before = before;
            After = after;
        }

        public EditTarget Target { get; }
        // Id of the object or link; empty for the others, which exist once.
        public string Key { get; }
        public JObject Before { get; }
        public JObject After { get; }

        internal bool ChangesNothing => JToken.DeepEquals(Before, After);

        internal EditChange Reversed() => new EditChange(Target, Key, After, Before);

        internal bool SameValueAs(in EditChange other) => Target == other.Target && Key == other.Key;
    }
}
