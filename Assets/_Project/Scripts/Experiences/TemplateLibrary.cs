using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences
{
    // A file of templates: the platform's (read-only) or the player's own.
    public class TemplateLibrary
    {
        public int format = ExperienceFormat.Current;
        public Dictionary<string, JObject> templates = new Dictionary<string, JObject>();
    }
}
