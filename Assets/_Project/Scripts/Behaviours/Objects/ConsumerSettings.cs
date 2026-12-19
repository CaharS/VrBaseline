using System;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class ConsumerSettings
    {
        public string kind = "energy";
        public float perUse = 1f;
        public float perSecond;
        // Optional: the child part holding the resource. Empty looks everywhere in the object.
        public string source = "";
    }
}
