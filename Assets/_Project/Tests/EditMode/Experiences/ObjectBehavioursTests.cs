using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class ObjectBehavioursTests
    {
        static TemplateLibrary Platform() =>
            ExperienceJson.ParseFile<TemplateLibrary>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, ContentFiles.PlatformTemplates)));

        static BehaviourDefinition Definition(string id)
        {
            Assert.IsTrue(BehaviourCatalog.TryGet(id, out BehaviourDefinition definition), id);
            return definition;
        }

        static List<string> On(ObjectData data) => data.behaviours.Where(entry => entry.Value.enabled).Select(entry => entry.Key).ToList();

        [Test]
        public void AnotherWayToMoveTakesThePlaceOfTheOneBefore()
        {
            var crate = new ObjectData { behaviours = { ["physical"] = new BehaviourData(), ["sound"] = new BehaviourData() } };

            List<string> replaced = ObjectBehaviours.Add(crate, Definition("grabbable"));
            CollectionAssert.AreEqual(new[] { "Physical" }, replaced);
            CollectionAssert.AreEquivalent(new[] { "sound", "grabbable" }, On(crate));

            replaced = ObjectBehaviours.SwitchOn(crate, "physical", Definition("physical"));
            CollectionAssert.AreEqual(new[] { "Grabbable" }, replaced);
            CollectionAssert.AreEquivalent(new[] { "physical", "sound" }, On(crate));
        }

        [Test]
        public void WhatItNeedsIsAddedAlong()
        {
            var block = new ObjectData();
            ObjectBehaviours.Add(block, Definition("usable"));
            CollectionAssert.AreEquivalent(new[] { "usable", "grabbable" }, On(block));

            // A lever can be used just as well.
            var lever = new ObjectData { behaviours = { ["mechanism"] = new BehaviourData() } };
            ObjectBehaviours.Add(lever, Definition("usable"));
            CollectionAssert.AreEquivalent(new[] { "usable", "mechanism" }, On(lever));
        }

        [Test]
        public void SomethingAddedBeforeIsOnlySwitchedOnAgain()
        {
            var data = new ObjectData { behaviours = { ["second-sound"] = new BehaviourData { type = "sound", enabled = false } } };

            ObjectBehaviours.Add(data, Definition("sound"));

            CollectionAssert.AreEqual(new[] { "second-sound" }, On(data));
        }

        [Test]
        public void PartsCannotMoveFreely()
        {
            var part = new ObjectData();

            Assert.IsNull(ObjectBehaviours.WhyNot(Definition("grabbable"), part, false));
            Assert.IsNotNull(ObjectBehaviours.WhyNot(Definition("grabbable"), part, true));
            Assert.IsNotNull(ObjectBehaviours.WhyNot(Definition("usable"), part, true));
            Assert.IsNull(ObjectBehaviours.WhyNot(Definition("mechanism"), part, true));
            Assert.IsNull(ObjectBehaviours.WhyNot(Definition("refill"), part, true));
        }

        [Test]
        public void ThePlatformKeepsItsOwnRules()
        {
            TemplateLibrary platform = Platform();
            var resolver = new TemplateResolver(platform.templates);
            foreach (string id in platform.templates.Keys)
                Check(id, resolver.ResolveTemplate(id), false);
        }

        static void Check(string path, ObjectData data, bool isPart)
        {
            List<BehaviourDefinition> behaviours = data.behaviours.Where(entry => entry.Value.enabled)
                .Select(entry => Definition(entry.Value.TypeFor(entry.Key))).ToList();
            Assert.LessOrEqual(behaviours.Count(behaviour => behaviour.Motion != ObjectMotion.Any), 1, path);
            foreach (BehaviourDefinition behaviour in behaviours)
            {
                Assert.IsNull(ObjectBehaviours.MissingFor(behaviour, data), $"{path}: {behaviour.Id}");
                Assert.IsNull(ObjectBehaviours.WhyNot(behaviour, data, isPart), $"{path}: {behaviour.Id}");
            }
            foreach (KeyValuePair<string, ObjectData> child in data.children)
                Check(path + "/" + child.Key, child.Value, true);
        }

        [Test]
        public void OnlyWhatTheObjectBroughtItselfCanBeRemoved()
        {
            TemplateLibrary platform = Platform();
            var document = new ExperienceDocument(new ExperienceData(), new TemplateResolver(platform.templates));
            string id = document.AddFromTemplate("flashlight", Vector3.zero, Vector3.zero);
            document.Change(id, "Add", data =>
            {
                ObjectBehaviours.Add(data, Definition("sound"));
                ObjectBehaviours.Add(data.children["lens"], Definition("confetti"));
            });

            CollectionAssert.AreEquivalent(new[] { "grabbable", "usable", "consumer" }, document.ReadInherited(id, "").behaviours.Keys);
            CollectionAssert.DoesNotContain(document.ReadInherited(id, "lens").behaviours.Keys, "confetti");
            CollectionAssert.Contains(document.ReadInherited(id, "slot").behaviours.Keys, "socket");

            document.Change(id, "Remove", data =>
            {
                data.behaviours.Remove("sound");
                data.behaviours.Remove("usable");
            });
            Assert.IsFalse(document.Read(id).behaviours.ContainsKey("sound"));
            Assert.IsFalse(document.Read(id).behaviours["usable"].enabled);
        }

        [Test]
        public void ChangedSettingsLeaveTheOthersAlone()
        {
            var data = new BehaviourData { settings = new Newtonsoft.Json.Linq.JObject { ["fromTheFuture"] = 5 } };

            data.ChangeSettings(Definition("spawner"), settings => ((VrBaseline.Behaviours.Objects.SpawnerSettings)settings).speed = 3f);

            Assert.AreEqual(2, data.settings.Count);
            Assert.AreEqual(3f, (float)data.settings["speed"]);
        }
    }
}
