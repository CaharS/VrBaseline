using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Tests.Experiences
{
    public class JoiningTests
    {
        const string File = @"{ 'format': 1, 'name': 'Test',
            'templates': {
                'lamp': { 'shape': 'Cube', 'children': { 'bulb': { 'shape': 'Sphere', 'position': [0, 1, 0], 'behaviours': { 'light': {} } }, 'spark': { 'shape': 'Sphere' } },
                    'behaviours': { 'button': {} },
                    'links': { 'on': { 'from': ':button.isPressed', 'to': 'bulb:light.on' } },
                    'rules': { 'flash': { 'when': [{ 'port': 'button.pressed' }], 'do': [{ 'kind': 'Hide', 'target': 'bulb' }] } } } },
            'objects': {
                'left': { 'shape': 'Cube', 'name': 'Left', 'position': [1, 0, 0] },
                'right': { 'shape': 'Sphere', 'position': [3, 1, 0], 'rotation': [0, 90, 0] },
                'hammer': { 'shape': 'Cube', 'position': [0, 1, 2], 'rotation': [0, 90, 0], 'behaviours': { 'grabbable': {} } },
                'crate': { 'shape': 'Cube', 'position': [0, 1, 4], 'behaviours': { 'grabbable': {} } },
                'lamp': { 'template': 'lamp', 'position': [0, 0, 5] },
                'door': { 'shape': 'Cube', 'behaviours': { 'mechanism': {} } } },
            'links': { 'open': { 'from': 'lamp:button.isPressed', 'to': 'door:mechanism.target' }, 'glow': { 'from': 'door:mechanism.value', 'to': 'lamp/bulb:light.on' } },
            'rules': { 'hit': { 'when': [{ 'target': 'left', 'port': 'hit.hit' }], 'do': [{ 'kind': 'Move', 'target': 'crate', 'to': 'right' }, { 'kind': 'Hide', 'target': '@trigger' }, { 'kind': 'Hide', 'target': 'lamp/bulb' }] } } }";

        ExperienceDocument _document;

        [SetUp]
        public void SetUp() => _document = Open(ExperienceJson.ParseFile<ExperienceData>(File));

        static ExperienceDocument Open(ExperienceData data) => new ExperienceDocument(data, new TemplateResolver(data.templates));

        static void AreClose(Vector3 expected, Vector3 actual) => Assert.Less((expected - actual).magnitude, 0.001f, $"expected {expected}, was {actual}");

        [Test]
        public void ShapesBecomeOneObject()
        {
            string whole = _document.Join(new[] { "left", "right" });

            Assert.AreEqual("group", whole);
            Assert.AreEqual("Group", _document.NameOf(whole));
            CollectionAssert.IsNotSubsetOf(new[] { "left" }, _document.Data.objects.Keys);
            ObjectData group = _document.Read(whole);
            AreClose(new Vector3(1f, 0f, 0f), group.position);
            CollectionAssert.AreEquivalent(new[] { "left", "right" }, group.children.Keys);
            AreClose(new Vector3(2f, 1f, 0f), group.children["right"].position);
            Assert.AreEqual("group/left", _document.Data.rules["hit"].when.Single().target);
            Assert.AreEqual("group/right", _document.Data.rules["hit"].actions[0].to);
            Assert.AreEqual("@trigger", _document.Data.rules["hit"].actions[1].target);
        }

        [Test]
        public void WhatIsPutOnAHammerIsHeldWithIt()
        {
            string whole = _document.Join(new[] { "right", "hammer", "crate" });

            Assert.AreEqual("hammer", whole);
            ObjectData hammer = _document.Read(whole);
            Assert.IsTrue(hammer.behaviours["grabbable"].enabled);
            Assert.IsFalse(hammer.children["crate"].behaviours["grabbable"].enabled);
            // The hammer is turned by 90 degrees, so ahead of it is to the right.
            AreClose(new Vector3(2f, 0f, 3f), hammer.children["right"].position);
            Assert.AreEqual("hammer/crate", _document.Data.rules["hit"].actions[0].target);
        }

        [Test]
        public void SplittingBringsEverythingBackWhereItWas()
        {
            Dictionary<string, ObjectData> before = _document.Data.objects.Keys.ToDictionary(id => id, id => _document.Read(id));
            _document.Join(new[] { "left", "right", "door" });

            CollectionAssert.AreEquivalent(new[] { "left", "right", "door" }, _document.Split("group"));

            CollectionAssert.AreEquivalent(before.Keys, _document.Data.objects.Keys);
            foreach (string id in before.Keys)
            {
                AreClose(before[id].position, _document.Read(id).position);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(before[id].rotation), Quaternion.Euler(_document.Read(id).rotation)), 0.05f, id);
            }
            Assert.AreEqual("left", _document.Data.rules["hit"].when.Single().target);
            Assert.AreEqual("door:mechanism.target", _document.Data.links["open"].to);
        }

        [Test]
        public void PiecesOfSomethingThatWasHeldCanBeHeld()
        {
            _document.Join(new[] { "hammer", "crate", "left" });

            CollectionAssert.AreEquivalent(new[] { "crate", "left" }, _document.Split("hammer"));

            Assert.IsTrue(_document.Read("hammer").behaviours["grabbable"].enabled, "still has a shape of its own");
            Assert.IsTrue(_document.Read("crate").behaviours["grabbable"].enabled, "could be held before");
            Assert.IsEmpty(_document.Read("left").behaviours);

            string group = _document.Join(new[] { "left", "right" });
            _document.Change(group, "Grab", data => data.behaviours["grabbable"] = new BehaviourData());
            foreach (string piece in _document.Split(group))
                Assert.IsTrue(_document.Read(piece).behaviours["grabbable"].enabled, piece);
            Assert.IsFalse(_document.Data.objects.ContainsKey(group));
        }

        [Test]
        public void WhatAnObjectKnowsAboutItsPartsStaysTrueOutside()
        {
            CollectionAssert.AreEquivalent(new[] { "bulb", "spark" }, _document.Split("lamp"));

            ObjectData lamp = _document.Read("lamp");
            Assert.IsFalse(lamp.children["bulb"].enabled, "what a template brings is only switched off");
            Assert.IsFalse(lamp.links["on"].enabled);
            Assert.IsFalse(lamp.rules["flash"].enabled);
            LinkData on = _document.Data.links["on"];
            Assert.AreEqual("lamp:button.isPressed", on.from);
            Assert.AreEqual("bulb:light.on", on.to);
            Assert.AreEqual("bulb:light.on", _document.Data.links["glow"].to);
            RuleData flash = _document.Data.rules["flash"];
            Assert.AreEqual("lamp", flash.when.Single().target);
            Assert.AreEqual("bulb", flash.actions.Single().target);
            AreClose(new Vector3(0f, 1f, 5f), _document.Read("bulb").position);
        }

        [Test]
        public void PartsCanBeJoinedInsideTheirObject()
        {
            string inner = _document.Join(new[] { "lamp/bulb", "lamp/spark" });

            Assert.AreEqual("lamp/group", inner);
            ObjectData lamp = _document.Read("lamp");
            Assert.AreEqual("group/bulb:light.on", lamp.links["on"].to);
            Assert.AreEqual("group/bulb", lamp.rules["flash"].actions.Single().target);
            Assert.AreEqual("lamp/group/bulb:light.on", _document.Data.links["glow"].to);
            Assert.AreEqual("lamp/group/bulb", _document.Data.rules["hit"].actions[2].target);

            _document.DeleteParts(new[] { "lamp/group/bulb" });

            Assert.IsFalse(_document.Data.links.ContainsKey("glow"));
            Assert.AreEqual(2, _document.Data.rules["hit"].actions.Length);
            Assert.IsFalse(_document.Read("lamp").links["on"].enabled);
        }

        [Test]
        public void AnotherThingGoesIntoTheBundleThatIsThere()
        {
            string group = _document.Join(new[] { "left", "right" });

            Assert.AreEqual(group, _document.Join(new[] { "door", group }));

            CollectionAssert.AreEquivalent(new[] { "left", "right", "door" }, _document.Read(group).children.Keys);
        }

        [Test]
        public void CopiedPartsStandBesideTheOriginal()
        {
            string copy = _document.DuplicateParts(new[] { "lamp/bulb" }, Vector3.right).Single();

            Assert.AreEqual("lamp/bulb-2", copy);
            AreClose(new Vector3(1f, 1f, 0f), _document.Read(copy).position);
            Assert.IsTrue(_document.Read(copy).behaviours.ContainsKey("light"));
        }

        [Test]
        public void WhatIsTooDeepIsRefusedAndNothingChanges()
        {
            var chain = new ObjectData { shape = ObjectShape.Cube };
            for (int i = 0; i < TemplateResolver.MaxDepth; i++)
                chain = new ObjectData { shape = ObjectShape.Cube, children = { { "next", chain } } };
            string deep = _document.Add(chain);
            JObject before = ExperienceJson.From(_document.Data);
            string last = _document.UndoLabel;

            Assert.Throws<System.InvalidOperationException>(() => _document.Join(new[] { "left", deep }));

            Assert.IsTrue(JToken.DeepEquals(before, ExperienceJson.From(_document.Data)));
            Assert.AreEqual(last, _document.UndoLabel);
        }

        static IEnumerable<string> BuiltIn()
        {
            string index = System.IO.File.ReadAllText(Path.Combine(Application.streamingAssetsPath, ContentFiles.BuiltInIndex));
            return ExperienceLibrary.ReadIndex(index).Select(entry => entry.Location);
        }

        // Whatever a link or rule was about is found again, wherever it went.
        [TestCaseSource(nameof(BuiltIn))]
        public void NothingGetsLostInShippedExperiences(string file)
        {
            string Read(string path) => System.IO.File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile(file)));
            var platform = ExperienceJson.ParseFile<TemplateLibrary>(Read(ContentFiles.PlatformTemplates));
            var document = new ExperienceDocument(data, new TemplateResolver(data.templates, platform.templates));
            JObject before = ExperienceJson.From(document.Data);
            List<string> ids = data.links.Values.SelectMany(link => new[] { link.from, link.to })
                .Concat(data.rules.Values.SelectMany(rule => rule.Steps).Select(step => step.target).Where(RuleTargets.IsObject))
                .Select(ExperienceDocument.ObjectOf).Distinct().Where(id => Fits(document.Read(id))).Take(12).ToList();
            if (ids.Count < 2)
                ids = data.objects.Keys.Where(id => Fits(document.Read(id))).Take(4).ToList();

            int links = data.links.Count, rules = data.rules.Count;
            string whole = document.Join(ids);
            Assert.AreEqual(links, document.Data.links.Count);
            Assert.AreEqual(rules, document.Data.rules.Count);
            AllAreThere(document);
            document.Split(whole);
            AllAreThere(document);

            document.Undo();
            document.Undo();
            foreach (string part in new[] { "objects", "links", "rules" })
                Assert.IsTrue(JToken.DeepEquals(before[part], ExperienceJson.From(document.Data)[part]), part);
        }

        // Twelve of them stay within what one object may have. The rails of the mine cart are as deep as it gets already.
        static bool Fits(ObjectData data) => data.CountParts() < 150 && data.CountLevels() < TemplateResolver.MaxDepth;

        static void AllAreThere(ExperienceDocument document)
        {
            foreach (LinkData link in document.Data.links.Values)
            {
                foreach (string end in new[] { link.from, link.to })
                    Assert.IsNotNull(document.Read(end.Substring(0, end.IndexOf(':'))), end);
            }
            foreach (RuleStep step in document.Data.rules.Values.SelectMany(rule => rule.Steps).Where(step => RuleTargets.IsObject(step.target)))
                Assert.IsNotNull(document.Read(step.target), step.target);
        }
    }
}
