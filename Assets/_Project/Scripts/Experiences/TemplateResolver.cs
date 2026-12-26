using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // Fills in objects from their template chain (base, variant, placed object) and reduces them again for
    // saving. Libraries are searched in order, so an experience's own templates come before the platform's.
    public sealed class TemplateResolver
    {
        const string TemplateField = "template";
        const string ChildrenField = "children";
        const string BehavioursField = "behaviours";
        const string LinksField = "links";
        const string RulesField = "rules";
        internal const int MaxDepth = 16;
        // A few templates nested in each other can multiply into millions of parts.
        internal const int MaxParts = 2000;

        readonly List<IReadOnlyDictionary<string, JObject>> _libraries = new List<IReadOnlyDictionary<string, JObject>>();
        int _parts;

        public TemplateResolver(params IReadOnlyDictionary<string, JObject>[] libraries)
        {
            foreach (IReadOnlyDictionary<string, JObject> library in libraries)
            {
                if (library != null)
                    _libraries.Add(library);
            }
        }

        public bool TryGetTemplate(string id, out JObject template)
        {
            for (int i = 0; i < _libraries.Count; i++)
            {
                if (_libraries[i].TryGetValue(id, out template))
                    return true;
            }
            template = null;
            return false;
        }

        public ObjectData ResolveTemplate(string id) => Resolve(new JObject { [TemplateField] = id });

        // Throws when a template is missing or contains itself, or when the object has too many parts.
        public ObjectData Resolve(JObject changes)
        {
            _parts = 0;
            return Normalize(Expand(changes, 0));
        }

        // The smallest form that resolves to the same object: what goes into files.
        public JObject Reduce(ObjectData data)
        {
            JObject full = ExperienceJson.From(Normalize(ExperienceJson.From(data)));
            return ReduceNode(full, null);
        }

        JObject ReduceNode(JObject full, JObject parent)
        {
            string template = TemplateOf(full);
            string inherited = parent != null ? TemplateOf(parent) : "";
            bool replaced = parent != null && template != inherited;
            if (replaced)
            {
                // The part was given another template: the old part's values would shine through, so write everything.
                parent = new JObject { [ChildrenField] = new JObject() };
            }
            else if (parent == null)
            {
                ObjectData defaults = template.Length > 0 ? ResolveTemplate(template) : new ObjectData();
                parent = ExperienceJson.From(defaults);
                parent[TemplateField] = "";
            }

            var children = (JObject)full[ChildrenField];
            var parentChildren = (JObject)parent[ChildrenField];
            full = (JObject)full.DeepClone();
            full.Remove(ChildrenField);
            JObject changes = ObjectDiff.Changes(Without(parent, ChildrenField), full);
            if (!replaced)
            {
                ShortenNew(changes, full, parent, BehavioursField, DefaultBehaviour);
                ShortenNew(changes, full, parent, LinksField, (key, link) => ExperienceJson.From(new LinkData()));
                ShortenNew(changes, full, parent, RulesField, (key, rule) => ExperienceJson.From(new RuleData()));
            }

            var childChanges = new JObject();
            foreach (JProperty child in children.Properties())
            {
                var parentChild = parentChildren[child.Name] as JObject;
                JObject reduced = ReduceNode((JObject)child.Value, parentChild);
                if (reduced.HasValues || parentChild == null)
                    childChanges[child.Name] = reduced;
            }
            foreach (JProperty child in parentChildren.Properties())
            {
                if (children[child.Name] == null)
                    childChanges[child.Name] = new JObject { ["enabled"] = false };
            }
            if (childChanges.HasValues)
                changes[ChildrenField] = childChanges;
            return changes;
        }

        // Entries the parent does not have are written as differences from a fresh entry.
        static void ShortenNew(JObject changes, JObject full, JObject parent, string field, Func<string, JObject, JObject> createDefault)
        {
            var inherited = (JObject)parent[field];
            foreach (JProperty entry in ((JObject)full[field]).Properties())
            {
                if (inherited[entry.Name] == null)
                {
                    var value = (JObject)entry.Value;
                    changes[field][entry.Name] = ObjectDiff.Changes(createDefault(entry.Name, value), value);
                }
            }
        }

        static JObject DefaultBehaviour(string key, JObject entry)
        {
            var data = new BehaviourData();
            string type = ExperienceJson.To<BehaviourData>(entry).TypeFor(key);
            if (BehaviourCatalog.TryGet(type, out BehaviourDefinition definition))
                data.settings = ExperienceJson.From(Activator.CreateInstance(definition.SettingsType));
            return ExperienceJson.From(data);
        }

        // Template chain first, then the children, each of which may name a template of its own.
        JObject Expand(JObject changes, int depth)
        {
            if (depth > MaxDepth)
                throw new InvalidOperationException($"Template '{TemplateOf(changes)}' contains itself.");
            if (++_parts > MaxParts)
                throw new InvalidOperationException($"An object may have at most {MaxParts} parts.");
            JObject merged = Flatten(changes);
            if (merged[ChildrenField] is JObject children)
            {
                var expanded = new JObject();
                foreach (JProperty child in children.Properties())
                    expanded[child.Name] = Expand((JObject)child.Value, depth + 1);
                merged[ChildrenField] = expanded;
            }
            return merged;
        }

        JObject Flatten(JObject changes)
        {
            var chain = new List<JObject> { changes };
            var seen = new HashSet<string>();
            for (string id = TemplateOf(changes); id.Length > 0; id = TemplateOf(chain[chain.Count - 1]))
            {
                if (!seen.Add(id))
                    throw new InvalidOperationException($"Template '{id}' is based on itself.");
                if (!TryGetTemplate(id, out JObject template))
                    throw new KeyNotFoundException($"Template '{id}' does not exist.");
                chain.Add(template);
            }

            var result = new JObject();
            for (int i = chain.Count - 1; i >= 0; i--)
                result = ObjectDiff.Merge(result, chain[i]);
            return result;
        }

        // Every field present, so comparing two objects compares meanings and not how they were written.
        static ObjectData Normalize(JObject expanded)
        {
            var data = ExperienceJson.To<ObjectData>(expanded);
            NormalizeBehaviours(data);
            return data;
        }

        static void NormalizeBehaviours(ObjectData data)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition))
                    entry.Value.settings = ExperienceJson.From(ExperienceJson.To(entry.Value.settings, definition.SettingsType));
            }
            foreach (ObjectData child in data.children.Values)
                NormalizeBehaviours(child);
        }

        static string TemplateOf(JObject node) => node.Value<string>(TemplateField) ?? "";

        static JObject Without(JObject node, string field)
        {
            var copy = (JObject)node.DeepClone();
            copy.Remove(field);
            return copy;
        }
    }
}
