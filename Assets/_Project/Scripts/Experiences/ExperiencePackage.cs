namespace VrBaseline.Experiences
{
    // Everything in a .vrb file. data is null when only the header was read.
    public class ExperiencePackage
    {
        public ExperienceManifest manifest = new ExperienceManifest();
        public ExperienceData data;
        // JPEG, or null.
        public byte[] cover;
    }
}
