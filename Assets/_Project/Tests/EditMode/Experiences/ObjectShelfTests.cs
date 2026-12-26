using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class ObjectShelfTests
    {
        static readonly Dictionary<string, JObject> s_None = new Dictionary<string, JObject>();

        static Dictionary<string, JObject> Read(string path) =>
            ExperienceJson.ParseFile<TemplateLibrary>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path))).templates;

        static Dictionary<string, JObject> Things() => Read(ContentFiles.ThingTemplates);

        // Fails when a thing has the name of a base object.
        static Dictionary<string, JObject> Platform() =>
            Read(ContentFiles.PlatformTemplates).Concat(Things()).ToDictionary(entry => entry.Key, entry => entry.Value);

        [Test]
        public void EverythingOnTheShelfCanBeAdded()
        {
            Dictionary<string, JObject> platform = Platform();
            var document = new ExperienceDocument(new ExperienceData(), new TemplateResolver(platform));
            var resolver = new TemplateResolver(platform);

            List<ObjectShelf.Item> items = ObjectShelf.Build(platform, Things(), s_None, s_None).SelectMany(section => section.Items).ToList();

            foreach (ObjectShelf.Item item in items)
            {
                Assert.IsNotEmpty(item.Name);
                Assert.IsNotEmpty(item.Description, item.Name);
                Assert.DoesNotThrow(() => document.Add(resolver.Resolve(item.Object)), item.Name);
            }
            Assert.AreEqual(items.Count, document.Data.objects.Count);
            Assert.AreEqual(items.Count, items.Select(item => item.Key).Distinct().Count());
            CollectionAssert.IsSubsetOf(platform.Keys, items.Select(item => item.Object.Value<string>("template")));
        }

        // Each kind of thing fills one page: furniture, nature, food, weapons.
        [Test]
        public void ThingsHaveATabOfTheirOwn()
        {
            Dictionary<string, JObject> things = Things();

            List<ObjectShelf.Section> sections = ObjectShelf.Build(Platform(), things, s_None, s_None);

            CollectionAssert.AreEqual(new[] { "Shapes", "Things", "Objects", "Basics" }, sections.Select(section => section.Title));
            CollectionAssert.AreEqual(things.Keys, sections[1].Items.Select(item => item.Template));
            Assert.IsEmpty(sections.Skip(2).SelectMany(section => section.Items).Select(item => item.Template).Intersect(things.Keys));
            Assert.AreEqual(4 * ShelfPanelView.ItemsPerPage, things.Count);
        }

        // Placeholders that stay cheap: few parts, few colours, nothing but plain shapes.
        [Test]
        public void ThingsAreMadeOfAFewPlainShapes()
        {
            var resolver = new TemplateResolver(Platform());
            var colors = new HashSet<Color>();
            foreach (string id in Things().Keys)
            {
                ObjectData data = resolver.ResolveTemplate(id);
                Assert.LessOrEqual(data.CountParts(), 25, id);
                Collect(data);
            }
            Assert.LessOrEqual(colors.Count, 18);

            void Collect(ObjectData data)
            {
                Assert.IsEmpty(data.material);
                if (data.shape != ObjectShape.None)
                    colors.Add(data.color);
                foreach (ObjectData child in data.children.Values)
                    Collect(child);
            }
        }

        [Test]
        public void ShapesKeepTheirShapeAndSize()
        {
            Dictionary<string, JObject> platform = Platform();
            ObjectShelf.Item pillar = ObjectShelf.Build(platform, s_None, s_None, s_None)[0].Items.Single(item => item.Name == "Pillar");

            ObjectData data = new TemplateResolver(platform).Resolve(pillar.Object);

            Assert.AreEqual(ObjectShape.Cylinder, data.shape);
            Assert.AreEqual(new Vector3(0.3f, 2.5f, 0.3f), data.size);
            Assert.AreEqual("Pillar", data.name);
        }

        [Test]
        public void OnlySectionsWithSomethingInThemAreShown()
        {
            var own = new Dictionary<string, JObject> { ["tall-post"] = new JObject { ["shape"] = "Cube" } };

            List<ObjectShelf.Section> sections = ObjectShelf.Build(s_None, s_None, own, s_None);

            CollectionAssert.AreEqual(new[] { "Shapes", "In here" }, sections.Select(section => section.Title));
            Assert.AreEqual("tall-post", sections[1].Items[0].Name);
        }
    }
}
