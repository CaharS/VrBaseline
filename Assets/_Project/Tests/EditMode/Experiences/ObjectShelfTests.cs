using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class ObjectShelfTests
    {
        static readonly Dictionary<string, JObject> s_None = new Dictionary<string, JObject>();

        static TemplateLibrary Platform() =>
            ExperienceJson.ParseFile<TemplateLibrary>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, ContentFiles.PlatformTemplates)));

        [Test]
        public void EverythingOnTheShelfCanBeAdded()
        {
            TemplateLibrary platform = Platform();
            var document = new ExperienceDocument(new ExperienceData(), new TemplateResolver(platform.templates));
            var resolver = new TemplateResolver(platform.templates);

            List<ObjectShelf.Item> items = ObjectShelf.Build(platform.templates, s_None, s_None).SelectMany(section => section.Items).ToList();

            foreach (ObjectShelf.Item item in items)
            {
                Assert.IsNotEmpty(item.Name);
                Assert.IsNotEmpty(item.Description, item.Name);
                Assert.DoesNotThrow(() => document.Add(resolver.Resolve(item.Object)), item.Name);
            }
            Assert.AreEqual(items.Count, document.Data.objects.Count);
            Assert.AreEqual(items.Count, items.Select(item => item.Key).Distinct().Count());
            CollectionAssert.IsSubsetOf(platform.templates.Keys, items.Select(item => item.Object.Value<string>("template")));
        }

        [Test]
        public void ShapesKeepTheirShapeAndSize()
        {
            TemplateLibrary platform = Platform();
            ObjectShelf.Item pillar = ObjectShelf.Build(platform.templates, s_None, s_None)[0].Items.Single(item => item.Name == "Pillar");

            ObjectData data = new TemplateResolver(platform.templates).Resolve(pillar.Object);

            Assert.AreEqual(ObjectShape.Cylinder, data.shape);
            Assert.AreEqual(new Vector3(0.3f, 2.5f, 0.3f), data.size);
            Assert.AreEqual("Pillar", data.name);
        }

        [Test]
        public void OnlySectionsWithSomethingInThemAreShown()
        {
            var own = new Dictionary<string, JObject> { ["tall-post"] = new JObject { ["shape"] = "Cube" } };

            List<ObjectShelf.Section> sections = ObjectShelf.Build(s_None, own, s_None);

            CollectionAssert.AreEqual(new[] { "Shapes", "In here" }, sections.Select(section => section.Title));
            Assert.AreEqual("tall-post", sections[1].Items[0].Name);
        }
    }
}
