using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json.Linq;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // The objects the player keeps for every experience. They are only based on what the platform brings, so they
    // work anywhere, and every one gets an id nobody else has: experiences take copies along under the same ids.
    public sealed class PersonalShelf
    {
        const int MarkLength = 8;

        readonly Dictionary<string, JObject> _templates;
        readonly Dictionary<string, JObject> _gone = new Dictionary<string, JObject>();
        readonly IReadOnlyDictionary<string, JObject> _platform;
        readonly Action<TemplateLibrary> _write;

        // write: throws when it fails, and then nothing is changed.
        public PersonalShelf(TemplateLibrary library, IReadOnlyDictionary<string, JObject> platform, Action<TemplateLibrary> write)
        {
            _templates = library.templates;
            _platform = platform;
            _write = write;
        }

        public IReadOnlyDictionary<string, JObject> Templates => _templates;
        // Taken off since the game was started. The experience that is open may still have some, or get them back by undoing.
        public IReadOnlyDictionary<string, JObject> Gone => _gone;

        // from: what the object was made with. Things it makes new ones of come along. Returns its id.
        public string Keep(string name, ObjectData data, TemplateResolver from)
        {
            var added = new Dictionary<string, JObject>();
            data.name = name;
            string id = Add(NewId(name), data, from, new Dictionary<string, string>(), added);
            Change(templates =>
            {
                foreach (KeyValuePair<string, JObject> entry in added)
                    templates.Add(entry.Key, entry.Value);
            });
            return id;
        }

        public void Rename(string id, string name) => Change(templates =>
        {
            var renamed = (JObject)templates[id].DeepClone();
            renamed["name"] = name;
            templates[id] = renamed;
        });

        public void Remove(string id)
        {
            JObject template = _templates[id];
            Change(templates => templates.Remove(id));
            _gone[id] = template;
        }

        // The id of another one that makes new ones of it, or null.
        public string NeededBy(string id)
        {
            var resolver = new TemplateResolver(_templates, _platform);
            foreach (KeyValuePair<string, JObject> entry in _templates)
            {
                if (entry.Key != id && TemplateUsage.Collect(entry.Value, resolver).Contains(id))
                    return entry.Key;
            }
            return null;
        }

        void Change(Action<Dictionary<string, JObject>> edit)
        {
            var after = new Dictionary<string, JObject>(_templates);
            edit(after);
            _write(new TemplateLibrary { templates = after });
            edit(_templates);
        }

        // copies: the ids of what comes along, by those it had.
        string Add(string id, ObjectData data, TemplateResolver from, Dictionary<string, string> copies, Dictionary<string, JObject> added)
        {
            Ground(data, from, copies, added);
            JObject template = new TemplateResolver(_platform).Reduce(data);
            template.Remove("position");
            template.Remove("rotation");
            added.Add(id, template);
            return id;
        }

        // Nothing in it refers to what only one experience has.
        void Ground(ObjectData data, TemplateResolver from, Dictionary<string, string> copies, Dictionary<string, JObject> added)
        {
            while (data.template.Length > 0 && !IsSame(_platform, data.template, from))
                data.template = from.TryGetTemplate(data.template, out JObject template) ? template.Value<string>("template") ?? "" : "";
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (!BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition))
                    continue;
                foreach (FieldInfo field in definition.SettingsType.GetFields())
                {
                    if (!field.IsDefined(typeof(TemplateIdAttribute)))
                        continue;
                    var used = (string)field.GetValue(entry.Value.ReadSettings(definition));
                    string kept = Bring(used, from, copies, added);
                    if (kept != used)
                        entry.Value.ChangeSettings(definition, settings => field.SetValue(settings, kept));
                }
            }
            foreach (ObjectData child in data.children.Values)
                Ground(child, from, copies, added);
        }

        string Bring(string id, TemplateResolver from, Dictionary<string, string> copies, Dictionary<string, JObject> added)
        {
            if (string.IsNullOrEmpty(id) || !from.TryGetTemplate(id, out _) || IsSame(_platform, id, from) || IsSame(_templates, id, from))
                return id;
            if (copies.TryGetValue(id, out string copy))
                return copy;
            ObjectData data = from.ResolveTemplate(id);
            copy = NewId(data.name.Length > 0 ? data.name : id);
            // Known before it is looked into: it can make new ones of itself.
            copies.Add(id, copy);
            return Add(copy, data, from, copies, added);
        }

        // An experience can have its own under an id of the platform.
        static bool IsSame(IReadOnlyDictionary<string, JObject> library, string id, TemplateResolver from) =>
            library.TryGetValue(id, out JObject known) && from.TryGetTemplate(id, out JObject used) && JToken.DeepEquals(known, used);

        static string NewId(string name) => ExperienceDocument.IdFor(name) + "-" + Guid.NewGuid().ToString("N").Substring(0, MarkLength);
    }
}
