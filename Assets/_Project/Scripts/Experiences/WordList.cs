using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json.Linq;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // The tags and kinds of resources in use, so that nobody has to remember how one was written.
    public static class WordList
    {
        static HashSet<string> s_TagFields;
        static HashSet<string> s_ResourceFields;

        public static List<string> Tags(IEnumerable<JObject> objects) => Collect(objects, TagFields);

        public static List<string> Resources(IEnumerable<JObject> objects) => Collect(objects, ResourceFields);

        // Of one object, the parts of parts as "arm/handle".
        public static List<string> Parts(ObjectData data)
        {
            var paths = new List<string>();
            AddParts(data, "", paths);
            return paths;
        }

        static HashSet<string> TagFields =>
            s_TagFields ??= FieldNames(field => field.FieldType == typeof(string[]), nameof(ObjectData.tags));

        static HashSet<string> ResourceFields =>
            s_ResourceFields ??= FieldNames(field => field.GetCustomAttribute<WordAttribute>()?.Kind == WordKind.Resource);

        static HashSet<string> FieldNames(Predicate<FieldInfo> wanted, params string[] others)
        {
            var names = new HashSet<string>(others);
            foreach (BehaviourDefinition definition in BehaviourCatalog.All)
            {
                foreach (FieldInfo field in definition.SettingsType.GetFields())
                {
                    if (wanted(field))
                        names.Add(field.Name);
                }
            }
            return names;
        }

        static List<string> Collect(IEnumerable<JObject> objects, HashSet<string> fields)
        {
            var words = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (JObject node in objects)
                Collect(node, fields, words);
            words.Remove("");
            return new List<string>(words);
        }

        static void Collect(JObject node, HashSet<string> fields, SortedSet<string> words)
        {
            foreach (JProperty property in node.Properties())
            {
                if (property.Value is JObject inner)
                {
                    Collect(inner, fields, words);
                }
                else if (fields.Contains(property.Name))
                {
                    if (property.Value is JArray list)
                    {
                        foreach (JToken word in list)
                            words.Add((string)word);
                    }
                    else if (property.Value.Type == JTokenType.String)
                    {
                        words.Add((string)property.Value);
                    }
                }
            }
        }

        static void AddParts(ObjectData data, string path, List<string> paths)
        {
            foreach (KeyValuePair<string, ObjectData> child in data.children)
            {
                paths.Add(path + child.Key);
                AddParts(child.Value, path + child.Key + "/", paths);
            }
        }
    }
}
