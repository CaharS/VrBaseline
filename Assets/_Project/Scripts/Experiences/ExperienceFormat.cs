using System;
using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences
{
    public static class ExperienceFormat
    {
        public const int Current = 1;

        // Brings an older file up to date step by step; add a case per format change.
        public static void Upgrade(JObject file)
        {
            int format = file.Value<int?>("format") ?? 1;
            if (format > Current)
                throw new NotSupportedException($"This file needs a newer version of the platform (format {format}, supported {Current}).");
            file["format"] = Current;
        }
    }
}
