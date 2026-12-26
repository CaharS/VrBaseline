using System;

namespace VrBaseline.Experiences
{
    // One experience on the library wall.
    public sealed class LibraryEntry
    {
        internal LibraryEntry(LibrarySource source, string location, ExperienceManifest manifest)
        {
            Source = source;
            Location = location;
            Manifest = manifest;
        }

        public LibrarySource Source { get; }
        // Full path of a .vrb file or of a folder with the same in it, or the name of a built-in experience.
        public string Location { get; }
        public ExperienceManifest Manifest { get; }
        public byte[] Cover { get; internal set; }
        public DateTime Modified { get; internal set; }
        // Why it cannot be opened; null when it can.
        public string Error { get; internal set; }
        // Uses behaviours this version does not have: it opens, but they do nothing.
        public bool NeedsNewerPlatform { get; internal set; }

        // Shipped with the app and never written to.
        // Its files lie open.
        public bool IsFolder => !IsBuiltIn && ExperienceLibrary.IsFolder(Location);
        public bool IsBuiltIn => Source == LibrarySource.BuiltIn || Source == LibrarySource.Start;
    }
}
