using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class TemplateTests
    {
        Dictionary<string, JObject> _templates;

        [SetUp]
        public void SetUp() => _templates = new Dictionary<string, JObject>
        {
            ["base"] = JObject.Parse(@"{ ""size"": [0.1, 0.1, 0.1], ""color"": ""#0000FF"",
                ""behaviours"": { ""grabbable"": { ""settings"": { ""slipHeight"": 0.3 } } },
                ""children"": { ""slot"": { ""template"": ""slot"", ""position"": [0, 1, 0] } } }"),
            ["slot"] = JObject.Parse(@"{ ""behaviours"": { ""socket"": { ""settings"": { ""holdKg"": 3 } } } }"),
            ["variant"] = JObject.Parse(@"{ ""template"": ""base"", ""color"": ""#FF0000"",
                ""behaviours"": { ""grabbable"": { ""settings"": { ""fast"": true } }, ""usable"": {} } }"),
        };

        TemplateResolver Resolver => new TemplateResolver(_templates);

        static T Setting<T>(ObjectData data, string behaviour, string field) =>
            data.behaviours[behaviour].settings.Value<T>(field);

        [Test]
        public void EachLevelOnlyOverridesWhatItNames()
        {
            ObjectData placed = Resolver.Resolve(JObject.Parse(@"{ ""template"": ""variant"", ""position"": [1, 2, 3] }"));

            Assert.AreEqual(new Vector3(1f, 2f, 3f), placed.position);
            Assert.AreEqual(Color.red, placed.color);
            Assert.AreEqual(Vector3.one * 0.1f, placed.size);
            Assert.IsTrue(Setting<bool>(placed, "grabbable", "fast"));
            Assert.AreEqual(0.3f, Setting<float>(placed, "grabbable", "slipHeight"), 1e-5f);
            Assert.IsTrue(placed.behaviours.ContainsKey("usable"));
            Assert.AreEqual(3f, Setting<float>(placed.children["slot"], "socket", "holdKg"));
        }

        [Test]
        public void ChangingTheBaseChangesVariantsAndPlacedObjects()
        {
            JObject placed = Resolver.Reduce(Resolver.ResolveTemplate("variant"));
            _templates["base"]["size"] = new JArray(2f, 2f, 2f);
            _templates["base"]["color"] = "#00FF00";

            ObjectData after = Resolver.Resolve(placed);

            Assert.AreEqual(Vector3.one * 2f, after.size);
            Assert.AreEqual(Color.red, after.color, "the variant's own colour stays");
        }

        [Test]
        public void ReduceKeepsOnlyDifferences()
        {
            ObjectData data = Resolver.ResolveTemplate("variant");
            data.physics.mass = 4f;
            data.children["slot"].behaviours["socket"].settings["locked"] = true;

            JObject reduced = Resolver.Reduce(data);

            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(@"{ ""template"": ""variant"", ""physics"": { ""mass"": 4.0 },
                ""children"": { ""slot"": { ""behaviours"": { ""socket"": { ""settings"": { ""locked"": true } } } } } }"), reduced),
                reduced.ToString());
        }

        [Test]
        public void ReduceAndResolveRoundTrip()
        {
            ObjectData data = Resolver.ResolveTemplate("variant");
            data.name = "Mine";
            data.rotation = new Vector3(10f, 20.5f, 0f);
            data.tags = new[] { "a", "b" };
            data.behaviours["usable"].enabled = false;
            data.children["extra"] = new ObjectData { shape = ObjectShape.Sphere, template = "slot" };
            data.links["l"] = new LinkData { from = ":usable.used", to = ":x.y", scale = 0.1f };

            JObject text = JObject.Parse(ExperienceJson.Write(Resolver.Reduce(data)));
            ObjectData loaded = Resolver.Resolve(text);

            Assert.AreEqual(ExperienceJson.Write(Resolver.Resolve(Resolver.Reduce(data))), ExperienceJson.Write(loaded));
            Assert.AreEqual("Mine", loaded.name);
            Assert.AreEqual(data.rotation, loaded.rotation);
            Assert.AreEqual(data.tags, loaded.tags);
            Assert.IsFalse(loaded.behaviours["usable"].enabled);
            Assert.AreEqual(ObjectShape.Sphere, loaded.children["extra"].shape);
            Assert.AreEqual(0.1f, loaded.links["l"].scale);
        }

        [Test]
        public void GivingAPartAnotherTemplateRoundTrips()
        {
            _templates["other"] = JObject.Parse(@"{ ""shape"": ""Cube"" }");
            ObjectData data = Resolver.ResolveTemplate("variant");
            ObjectData replacement = Resolver.ResolveTemplate("other");
            replacement.position = Vector3.zero;
            data.children["slot"] = replacement;

            ObjectData slot = Resolver.Resolve(Resolver.Reduce(data)).children["slot"];

            Assert.AreEqual("other", slot.template);
            Assert.AreEqual(ObjectShape.Cube, slot.shape);
            Assert.AreEqual(Vector3.zero, slot.position);
            Assert.IsFalse(slot.behaviours.TryGetValue("socket", out BehaviourData old) && old.enabled);
        }

        [Test]
        public void RemovedInheritedPartsComeBackSwitchedOff()
        {
            ObjectData data = Resolver.ResolveTemplate("variant");
            data.behaviours.Remove("grabbable");
            data.children.Remove("slot");

            ObjectData loaded = Resolver.Resolve(Resolver.Reduce(data));

            Assert.IsFalse(loaded.behaviours["grabbable"].enabled);
            Assert.IsFalse(loaded.children["slot"].enabled);
        }

        [Test]
        public void UnknownBehaviourKeepsItsData()
        {
            JObject node = JObject.Parse(@"{ ""behaviours"": { ""from-the-future"": { ""version"": 7, ""settings"": { ""a"": [1, { ""b"": ""c"" }] } } } }");

            JObject reduced = Resolver.Reduce(Resolver.Resolve(node));

            Assert.IsTrue(JToken.DeepEquals(node, reduced), reduced.ToString());
        }

        [Test]
        public void MissingAndCircularTemplatesAreReported()
        {
            _templates["a"] = JObject.Parse(@"{ ""template"": ""b"" }");
            _templates["b"] = JObject.Parse(@"{ ""template"": ""a"" }");
            _templates["nested"] = JObject.Parse(@"{ ""children"": { ""self"": { ""template"": ""nested"" } } }");

            Assert.Throws<KeyNotFoundException>(() => Resolver.ResolveTemplate("nope"));
            Assert.Throws<InvalidOperationException>(() => Resolver.ResolveTemplate("a"));
            Assert.Throws<InvalidOperationException>(() => Resolver.ResolveTemplate("nested"));
        }

        [Test]
        public void PartsMayShareTheirOwnersBase()
        {
            _templates["pair"] = JObject.Parse(@"{ ""template"": ""slot"", ""children"": { ""second"": { ""template"": ""slot"" } } }");

            Assert.AreEqual(1, Resolver.ResolveTemplate("pair").children["second"].behaviours.Count);
        }
    }
}
