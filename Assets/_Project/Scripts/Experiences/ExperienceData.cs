using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences
{
    // An experience file. Objects and templates are kept as raw JSON differences; TemplateResolver fills them in.
    public class ExperienceData
    {
        public int format = ExperienceFormat.Current;
        public string name = "";
        // Null leaves the running settings alone.
        public ExperienceSettings settings;
        public SpawnData spawn = new SpawnData();
        public EnvironmentData environment = new EnvironmentData();
        public Dictionary<string, JObject> templates = new Dictionary<string, JObject>();
        public Dictionary<string, JObject> objects = new Dictionary<string, JObject>();
        // Between placed objects; paths start with the object's id.
        public Dictionary<string, LinkData> links = new Dictionary<string, LinkData>();
    }
}
