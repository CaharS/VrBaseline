using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using VrBaseline.Experiences.Models;

namespace VrBaseline.Experiences
{
    // Everything that can be added to an experience, sorted for the player: plain shapes to build with, things put
    // together from them, the platform's base objects and what is made of them, and then the templates of the
    // experience and the player.
    public static class ObjectShelf
    {
        public const string Mine = "Mine";
        public const string Models = "Models";

        public sealed class Item
        {
            internal Item(string name, string description, JObject placed)
            {
                Name = name;
                Description = description;
                Object = placed;
                Key = placed.ToString(Formatting.None);
            }

            public string Name { get; }
            public string Description { get; }
            // As it is written in an experience, without a place.
            public JObject Object { get; }
            // The same for items that look the same.
            public string Key { get; }
            // Why it cannot be added; null when it can.
            public string Problem { get; internal set; }
            // Null when it is more than just a template, which is all that settings can name.
            public string Template => Object.Count == 1 ? Object.Value<string>("template") : null;
        }

        public sealed class Section
        {
            internal Section(string title) => Title = title;

            public string Title { get; }
            public List<Item> Items { get; } = new List<Item>();
        }

        // things: those of the platform that have a section of their own. Without empty sections, apart from the one for
        // models: how to get some is written there.
        public static List<Section> Build(IReadOnlyDictionary<string, JObject> platform, IReadOnlyDictionary<string, JObject> things,
            IReadOnlyDictionary<string, JObject> experience, IReadOnlyDictionary<string, JObject> personal, IReadOnlyList<ModelInfo> models = null)
        {
            var bases = new Section("Basics");
            var objects = new Section("Objects");
            foreach (KeyValuePair<string, JObject> entry in platform)
            {
                if (things.ContainsKey(entry.Key))
                    continue;
                (string.IsNullOrEmpty(entry.Value.Value<string>("template")) ? bases : objects).Items.Add(ItemFor(entry));
            }

            var sections = new List<Section> { Shapes(), SectionOf("Things", things), SectionOf(models), objects, bases, SectionOf("In here", experience, personal), SectionOf(Mine, personal) };
            sections.RemoveAll(section => section.Items.Count == 0 && (models == null || section.Title != Models));
            return sections;
        }

        // without: what is in a section of its own already.
        static Section SectionOf(string title, IReadOnlyDictionary<string, JObject> templates, IReadOnlyDictionary<string, JObject> without = null)
        {
            var section = new Section(title);
            foreach (KeyValuePair<string, JObject> entry in templates)
            {
                if (without == null || !without.ContainsKey(entry.Key))
                    section.Items.Add(ItemFor(entry));
            }
            return section;
        }

        static Section SectionOf(IReadOnlyList<ModelInfo> models)
        {
            var section = new Section(Models);
            for (int i = 0; models != null && i < models.Count; i++)
            {
                ModelInfo info = models[i];
                Vector3 size = info.PlacedSize;
                section.Items.Add(new Item(info.Name, info.Description, info.Error != null ? new JObject { ["template"] = "static", ["name"] = info.Name }
                    : new JObject
                    {
                        ["template"] = "static",
                        ["name"] = info.Name,
                        ["shape"] = nameof(ObjectShape.Model),
                        ["model"] = info.Id,
                        ["size"] = new JArray(Round(size.x), Round(size.y), Round(size.z)),
                        ["color"] = "#FFFFFF",
                    }) { Problem = info.Error });
            }
            return section;
        }

        static double Round(float length) => System.Math.Round(length, 4);

        static Item ItemFor(KeyValuePair<string, JObject> template)
        {
            string name = template.Value.Value<string>("name");
            return new Item(string.IsNullOrEmpty(name) ? template.Key : name, template.Value.Value<string>("description") ?? "",
                new JObject { ["template"] = template.Key });
        }

        static Section Shapes()
        {
            var section = new Section("Shapes");
            void Add(string name, string description, ObjectShape shape, float x, float y, float z) => section.Items.Add(new Item(name, description,
                new JObject { ["template"] = "static", ["name"] = name, ["shape"] = shape.ToString(), ["size"] = new JArray(x, y, z) }));

            Add("Block", "Pull its handles to make it any size.", ObjectShape.Cube, 0.5f, 0.5f, 0.5f);
            Add("Sphere", "Always round, whatever its size.", ObjectShape.Sphere, 0.5f, 0.5f, 0.5f);
            Add("Cylinder", "A column, a plate or a pipe.", ObjectShape.Cylinder, 0.5f, 0.5f, 0.5f);
            Add("Capsule", "A cylinder with round ends.", ObjectShape.Capsule, 0.3f, 1f, 0.3f);
            Add("Floor", "4 by 4 metres to stand on.", ObjectShape.Cube, 4f, 0.1f, 4f);
            Add("Wall", "3 metres wide and 2.5 metres high.", ObjectShape.Cube, 3f, 2.5f, 0.1f);
            Add("Plank", "2 metres long. Tilt it for a ramp.", ObjectShape.Cube, 0.4f, 0.05f, 2f);
            Add("Pillar", "2.5 metres high.", ObjectShape.Cylinder, 0.3f, 2.5f, 0.3f);
            return section;
        }
    }
}
