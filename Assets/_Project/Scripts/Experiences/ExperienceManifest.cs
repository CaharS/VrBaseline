using System.Collections.Generic;

namespace VrBaseline.Experiences
{
    // What the library shows about an experience without opening it. Field names are part of the format.
    public class ExperienceManifest
    {
        public int format = VrbFile.Format;
        public string id = "";
        public string name = "";
        public string author = "";
        // The profile that saved the file; tells the player's own files from received ones.
        public string authorId = "";
        public string description = "";
        // App version that wrote the file.
        public string platform = "";
        // Behaviours the experience uses and the versions it was made with.
        public Dictionary<string, int> behaviours = new Dictionary<string, int>();
        public RemixSource remixOf;
    }
}
