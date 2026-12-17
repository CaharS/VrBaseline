using System;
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

        public bool Matches(ObjectTags objectTags)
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
    }
}
