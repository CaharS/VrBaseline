using System;
using System.Collections.Generic;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Filters
{
    // Decides which objects count. "all" matches every object (also untagged ones); an empty list matches none.
    [Serializable]
    public class TagFilter
    {
        public const string AnyTag = "all";

        public string[] tags = { AnyTag };

        public TagFilter() { }

        public TagFilter(params string[] tags) => this.tags = tags ?? Array.Empty<string>();

        public bool Matches(ObjectTags objectTags) => Matches(tags, objectTags);

        public static bool Matches(string[] tags, ObjectTags objectTags)
        {
            if (tags == null)
                return false;
            for (int i = 0; i < tags.Length; i++)
            {
                string tag = tags[i];
                if (string.Equals(tag, AnyTag, StringComparison.OrdinalIgnoreCase))
                    return true;
                if (objectTags != null && objectTags.Has(tag))
                    return true;
            }
            return false;
        }

        // One tag more, or less when it is there already. "all" stands alone, since it covers the others.
        public static string[] Toggle(string[] tags, string tag)
        {
            var kept = new List<string>();
            bool was = false;
            bool any = string.Equals(tag, AnyTag, StringComparison.OrdinalIgnoreCase);
            foreach (string other in tags ?? Array.Empty<string>())
            {
                if (string.Equals(other, tag, StringComparison.OrdinalIgnoreCase))
                    was = true;
                else if (!any && !string.Equals(other, AnyTag, StringComparison.OrdinalIgnoreCase))
                    kept.Add(other);
            }
            if (!was)
                kept.Add(tag);
            return kept.ToArray();
        }

        // For things without an ObjectTags component, such as the player's hands.
        public static bool Accepts(string[] tags, string tag)
        {
            if (tags == null)
                return false;
            for (int i = 0; i < tags.Length; i++)
            {
                if (string.Equals(tags[i], AnyTag, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(tags[i], tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
