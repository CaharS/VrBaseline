using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;

namespace VrBaseline.Experiences.Models
{
    // A model is known by its name and what is in its file: "chair-3fa9c21b04". Two players can both have a "chair",
    // and somebody who changes theirs does not change every experience with it. Files only say "chair".
    public static class ModelNames
    {
        const string Field = "model";
        const int MarkLength = 10;
        const int MaxNameLength = 40;

        // name: of its file, without the ending.
        public static string IdFor(string name, byte[] file)
        {
            string mark;
            using (SHA256 hash = SHA256.Create())
                mark = BitConverter.ToString(hash.ComputeHash(file), 0, MarkLength / 2).Replace("-", "").ToLowerInvariant();
            string words = ExperienceDocument.IdFor(name);
            if (words.EndsWith("-" + mark, StringComparison.Ordinal))
                words = words.Substring(0, words.Length - MarkLength - 1);
            if (words.Length > MaxNameLength)
                words = words.Substring(0, MaxNameLength).Trim('-');
            return words + "-" + mark;
        }

        // "chair" for "chair-3fa9c21b04", and what it is for anything else.
        public static string BaseOf(string id)
        {
            int start = id.Length - MarkLength;
            if (start < 2 || id[start - 1] != '-')
                return id;
            for (int i = start; i < id.Length; i++)
            {
                if (!(id[i] >= '0' && id[i] <= '9' || id[i] >= 'a' && id[i] <= 'f'))
                    return id;
            }
            return id.Substring(0, start - 1);
        }

        // To call it in front of the player.
        public static string TitleOf(string id) => ExperienceDocument.Words(BaseOf(id));

        // Of everything placed, and of every template that is needed for it or that the experience brings.
        public static HashSet<string> Collect(ExperienceData data, TemplateResolver resolver)
        {
            var used = new HashSet<string>();
            foreach (JObject node in data.objects.Values)
                Collect(node, used);
            foreach (JObject node in data.templates.Values)
                Collect(node, used);
            foreach (string id in TemplateUsage.Collect(data, resolver))
            {
                if (resolver.TryGetTemplate(id, out JObject template))
                    Collect(template, used);
            }
            return used;
        }

        public static void Collect(JObject node, ISet<string> used)
        {
            string model = node.Value<string>(Field);
            if (!string.IsNullOrEmpty(model))
                used.Add(model);
            if (!(node["children"] is JObject children))
                return;
            foreach (JProperty child in children.Properties())
                Collect((JObject)child.Value, used);
        }

        // The same experience with other names for its models. JSON is never changed in place.
        internal static ExperienceData Rename(ExperienceData data, IReadOnlyDictionary<string, string> names) =>
            names.Count == 0 ? data : data.With(Rename(data.templates, names), Rename(data.objects, names));

        static Dictionary<string, JObject> Rename(Dictionary<string, JObject> nodes, IReadOnlyDictionary<string, string> names)
        {
            var renamed = new Dictionary<string, JObject>(nodes.Count);
            var used = new HashSet<string>();
            foreach (KeyValuePair<string, JObject> entry in nodes)
            {
                used.Clear();
                Collect(entry.Value, used);
                JObject node = entry.Value;
                if (IsAnyIn(used, names))
                {
                    node = (JObject)node.DeepClone();
                    Rename(node, names);
                }
                renamed.Add(entry.Key, node);
            }
            return renamed;
        }

        // Whoever writes by hand may not care about large and small letters. names knows.
        static bool IsAnyIn(HashSet<string> models, IReadOnlyDictionary<string, string> names)
        {
            foreach (string model in models)
            {
                if (names.ContainsKey(model))
                    return true;
            }
            return false;
        }

        static void Rename(JObject node, IReadOnlyDictionary<string, string> names)
        {
            string model = node.Value<string>(Field);
            if (!string.IsNullOrEmpty(model) && names.TryGetValue(model, out string name))
                node[Field] = name;
            if (!(node["children"] is JObject children))
                return;
            foreach (JProperty child in children.Properties())
                Rename((JObject)child.Value, names);
        }
    }
}
