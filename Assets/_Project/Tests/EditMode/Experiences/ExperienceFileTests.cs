using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Experiences;
using VrBaseline.Player;
using Object = UnityEngine.Object;

namespace VrBaseline.Tests.Experiences
{
    public class ExperienceFileTests
    {
        GameObject _root;
        ObjectPalette _palette;
        TemplateLibrary _platform;

        static string Read(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));

        static IEnumerable<string> PlatformTemplates() =>
            Templates().Keys;

        static Dictionary<string, JObject> Templates() => ExperienceJson.ParseFile<TemplateLibrary>(Read(ContentFiles.PlatformTemplates)).templates
            .Concat(ExperienceJson.ParseFile<TemplateLibrary>(Read(ContentFiles.ThingTemplates)).templates).ToDictionary(entry => entry.Key, entry => entry.Value);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root");
            _palette = ScriptableObject.CreateInstance<ObjectPalette>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            foreach (string field in new[] { "_colored", "_seeThrough" })
                typeof(ObjectPalette).GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                    .SetValue(_palette, material);
            _platform = new TemplateLibrary { templates = Templates() };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_palette);
        }

        // Unlinked or unknown parts only log warnings, so any log fails the test.
        [TestCaseSource(nameof(PlatformTemplates))]
        public void PlatformTemplateBuildsWithoutWarnings(string id)
        {
            var resolver = new TemplateResolver(_platform.templates);
            ObjectData data = resolver.ResolveTemplate(id);
            ExperienceObject built = new ObjectBuilder(resolver, _palette, _root.transform).Build(id, data);

            LogAssert.NoUnexpectedReceived();
            Assert.IsFalse(built.gameObject.activeSelf);
            ObjectLinks links = built.GetComponent<ObjectLinks>();
            Assert.AreEqual(data.links.Values.Count(link => link.enabled), links != null ? links.Count : 0);
            foreach (XRBaseInteractable interactable in built.GetComponentsInChildren<XRBaseInteractable>(true))
                Assert.IsNotEmpty(interactable.colliders, interactable.name + " cannot be grabbed");
        }

        [Test]
        public void EveryNamedTemplateInThePlatformExists()
        {
            var resolver = new TemplateResolver(_platform.templates);
            var all = new ExperienceData();
            foreach (string id in _platform.templates.Keys)
                all.objects.Add(id, new JObject { ["template"] = id });

            foreach (string id in TemplateUsage.Collect(all, resolver))
                Assert.IsTrue(resolver.TryGetTemplate(id, out _), id);
        }

        [Test]
        public void BuiltInExperienceRoundTrips()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile("base-objects")));
            var resolver = new TemplateResolver(data.templates, _platform.templates);

            foreach (KeyValuePair<string, JObject> entry in data.objects)
            {
                ObjectData before = resolver.Resolve(entry.Value);
                ObjectData after = resolver.Resolve(resolver.Reduce(before));
                Assert.AreEqual(ExperienceJson.Write(before), ExperienceJson.Write(after), entry.Key);
            }
            string text = ExperienceJson.Write(data);
            Assert.AreEqual(text, ExperienceJson.Write(ExperienceJson.ParseFile<ExperienceData>(text)));
        }

        [Test]
        public void UnknownBehaviourBuildsTheObjectAndWarns()
        {
            var resolver = new TemplateResolver(_platform.templates);
            ObjectData data = resolver.Resolve(JObject.Parse(@"{ ""shape"": ""Cube"", ""behaviours"": { ""future"": {} } }"));
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("newer version of the platform"));

            ExperienceObject built = new ObjectBuilder(resolver, _palette, _root.transform).Build("x", data);

            Assert.IsNotNull(built.GetComponentInChildren<BoxCollider>(true));
        }

        [Test]
        public void EcoCanBeTurnedOffPerObject()
        {
            var resolver = new TemplateResolver(_platform.templates);
            var builder = new ObjectBuilder(resolver, _palette, _root.transform);

            ObjectData eager = resolver.Resolve(JObject.Parse(@"{ ""template"": ""ball"", ""physics"": { ""eco"": false } }"));

            Assert.IsNotNull(builder.Build("ball", resolver.ResolveTemplate("ball")).GetComponent<EcoMotion>());
            Assert.IsNull(builder.Build("eager", eager).GetComponent<EcoMotion>());
            Assert.IsNull(builder.Build("platform", resolver.ResolveTemplate("hover-platform")).GetComponent<EcoMotion>());
        }

        [Test]
        public void ThingsNobodySeesCanBePointedAtWhileEditing()
        {
            var resolver = new TemplateResolver(_platform.templates);
            var builder = new ObjectBuilder(resolver, _palette, _root.transform, true);
            ExperienceObject wind = builder.Build("wind", resolver.Resolve(JObject.Parse(@"{ ""behaviours"": { ""wind"": {} } }")));
            ExperienceObject words = builder.Build("words", resolver.Resolve(JObject.Parse(@"{ ""behaviours"": { ""text"": { ""settings"": { ""size"": 0.2 } } } }")));
            foreach (ExperienceObject built in new[] { wind, words })
            {
                built.gameObject.SetActive(true);
                builder.MakeReachable(built);
                Assert.IsTrue(built.GetComponentInChildren<Collider>().isTrigger);
            }

            Assert.IsNotNull(wind.GetComponentInChildren<MeshRenderer>());
            Assert.IsTrue(words.transform.Find("Marker") == null, "Words are visible and need no marker.");
        }

        // While editing, nothing may run or fall, but everything visible can be pointed at.
        [TestCaseSource(nameof(PlatformTemplates))]
        public void ObjectBeingEditedOnlyHasLooks(string id)
        {
            var resolver = new TemplateResolver(_platform.templates);
            ExperienceObject built = new ObjectBuilder(resolver, _palette, _root.transform, true).Build(id, resolver.ResolveTemplate(id));

            LogAssert.NoUnexpectedReceived();
            Assert.IsEmpty(built.GetComponentsInChildren<Rigidbody>(true));
            Assert.IsEmpty(built.GetComponentsInChildren<ObjectLinks>(true));
            Assert.IsEmpty(built.GetComponentsInChildren<XRBaseInteractable>(true));
            foreach (ICatalogBehaviour behaviour in built.GetComponentsInChildren<ICatalogBehaviour>(true))
                Assert.IsInstanceOf<IEditVisual>(behaviour);
            foreach (MeshRenderer shape in built.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (shape.name == ObjectBuilder.ShapeName)
                    Assert.IsNotNull(shape.GetComponent<Collider>(), shape.transform.parent.name);
            }
        }

        [Test]
        public void NewerFormatIsRefused() =>
            Assert.Throws<NotSupportedException>(() => ExperienceJson.ParseFile<ExperienceData>(@"{ ""format"": 99 }"));

        [Test]
        public void SettingsWriteEnumNamesAndStillReadNumbers()
        {
            var settings = new ExperienceSettings();
            settings.player.handMode = HandMode.AlwaysSolid;

            StringAssert.Contains("\"AlwaysSolid\"", settings.ToJson());
            ExperienceSettings old = ExperienceSettings.FromJson("{\"player\":{\"handMode\":" + (int)HandMode.AlwaysSolid + "}}");
            Assert.AreEqual(HandMode.AlwaysSolid, old.player.handMode);
        }
    }
}
