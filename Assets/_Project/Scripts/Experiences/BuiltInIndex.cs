using System.Collections.Generic;

namespace VrBaseline.Experiences
{
    // The experiences shipped with the app, in the order shown. A list is needed because folders inside an
    // Android app cannot be listed.
    public class BuiltInIndex
    {
        public class Entry
        {
            // File name in Experiences, without .json.
            public string file = "";
            public ExperienceManifest manifest = new ExperienceManifest();
        }

        public List<Entry> experiences = new List<Entry>();
    }
}
