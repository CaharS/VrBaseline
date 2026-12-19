using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences
{
    // Differences between two JSON objects. Nested objects (settings, parts, links) are compared inside;
    // plain values and lists are replaced as a whole.
    public static class ObjectDiff
    {
        const string Enabled = "enabled";

        // Returns a new object; neither input is changed.
        public static JObject Merge(JObject parent, JObject changes)
        {
            var result = (JObject)parent.DeepClone();
            foreach (JProperty change in changes.Properties())
            {
                if (change.Value is JObject inner && result[change.Name] is JObject existing)
                    result[change.Name] = Merge(existing, inner);
                else
                    result[change.Name] = change.Value.DeepClone();
            }
            return result;
        }

        // Merge(parent, Changes(parent, full)) gives full back, except that a part missing from full
        // comes back switched off: what a template brings cannot be deleted.
        public static JObject Changes(JObject parent, JObject full)
        {
            var changes = new JObject();
            foreach (JProperty property in full.Properties())
            {
                JToken before = parent[property.Name];
                if (before is JObject parentInner && property.Value is JObject fullInner)
                {
                    JObject inner = Changes(parentInner, fullInner);
                    if (inner.HasValues)
                        changes[property.Name] = inner;
                }
                else if (!JToken.DeepEquals(before, property.Value))
                {
                    changes[property.Name] = property.Value.DeepClone();
                }
            }

            foreach (JProperty property in parent.Properties())
            {
                if (full[property.Name] == null && property.Value is JObject part && part[Enabled] != null)
                    changes[property.Name] = new JObject { [Enabled] = false };
            }
            return changes;
        }
    }
}
