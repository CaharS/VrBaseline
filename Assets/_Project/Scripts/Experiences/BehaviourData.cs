using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences
{
    // settings stay raw JSON: a behaviour this platform version does not know survives loading and saving.
    public class BehaviourData
    {
        // Empty: the key in ObjectData.behaviours is the type. Filled in only to have two of one type.
        public string type = "";
        public int version = 1;
        public bool enabled = true;
        public JObject settings = new JObject();

        public string TypeFor(string key) => string.IsNullOrEmpty(type) ? key : type;
    }
}
