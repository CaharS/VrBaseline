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
    public class PersonalShelfTests
    {
        const string File = @"{ 'format': 1, 'name': 'Test',
            'templates': {
                'lantern': { 'template': 'post', 'name': 'Lantern', 'color': '#FF0000', 'children': { 'top': { 'size': [2, 2, 2] }, 'extra': { 'template': 'gem' } } },
                'gem': { 'template': 'ball', 'name': 'Gem', 'color': '#00FF00' },
                'machine': { 'shape': 'Cube', 'name': 'Machine', 'behaviours': { 'spawner': { 'settings': { 'template': 'gem' } } } },
                'endless': { 'shape': 'Cube', 'name': 'Endless', 'behaviours': { 'spawner': { 'settings': { 'template': 'endless' } } } } },
            'objects': {
                'lantern': { 'template': 'lantern', 'position': [1, 2, 3], 'rotation': [0, 90, 0], 'behaviours': { 'button': {} } },
                'machine': { 'template': 'machine' }, 'endless': { 'template': 'endless' }, 'other': { 'shape': 'Cube' } },
            'links': { 'glow': { 'from': 'lantern:button.isPressed', 'to': 'lantern/top:light.on' }, 'away': { 'from': 'lantern:button.isPressed', 'to': 'other:light.on' } },
            'rules': {
                'blink': { 'when': [{ 'target': 'lantern', 'port': 'button.pressed' }], 'do': [{ 'kind': 'Hide', 'target': 'lantern/top' }, { 'kind': 'Value', 'value': 'score', 'number': 1 }] },
                'both': { 'when': [{ 'target': 'lantern', 'port': 'button.pressed' }], 'do': [{ 'kind': 'Hide', 'target': 'other' }] } } }";

        static readonly Dictionary<string, JObject> s_Platform = new Dictionary<string, JObject>
        {
            { "ball", JObject.Parse("{ 'name': 'Ball', 'shape': 'Sphere' }") },
            { "post", JObject.Parse("{ 'name': 'Post', 'shape': 'Cube', 'children': { 'top': { 'shape': 'Sphere', 'behaviours': { 'light': {} } } } }") },
        };

        ExperienceData _data;
        ExperienceDocument _document;
        PersonalShelf _shelf;
        TemplateResolver _resolver;
        TemplateLibrary _written;

        [SetUp]
        public void SetUp()
        {
            _written = null;
            _data = ExperienceJson.ParseFile<ExperienceData>(File);
            _shelf = new PersonalShelf(new TemplateLibrary(), s_Platform, library => _written = library);
            _resolver = new TemplateResolver(_data.templates, _shelf.Templates, _shelf.Gone, s_Platform);
            _document = new ExperienceDocument(_data, _resolver);
        }

        // As another experience sees it, that has nothing of its own.
        ObjectData Elsewhere(string id) => new TemplateResolver(_shelf.Templates, s_Platform).ResolveTemplate(id);

        string Keep(string path, string name) => _shelf.Keep(name, _document.ReadAlone(path), _resolver);

        [Test]
        public void WhatIsKeptWorksInEveryExperience()
        {
            string id = Keep("lantern", "My lantern");

            StringAssert.StartsWith("my-lantern-", id);
            Assert.AreEqual("post", _shelf.Templates[id].Value<string>("template"), "based on what is there everywhere");
            Assert.IsNull(_shelf.Templates[id]["position"]);
            Assert.IsNull(_shelf.Templates[id]["rotation"]);
            ObjectData kept = Elsewhere(id);
            Assert.AreEqual("My lantern", kept.name);
            Assert.AreEqual(Color.red, kept.color);
            Assert.AreEqual(Vector3.one * 2f, kept.children["top"].size);
            Assert.AreEqual(ObjectShape.Sphere, kept.children["extra"].shape);
            Assert.AreEqual(Color.green, kept.children["extra"].color);
            CollectionAssert.AreEqual(new[] { id }, _written.templates.Keys);
        }

        [Test]
        public void OnlyWhatIsAboutItselfComesAlong()
        {
            ObjectData kept = Elsewhere(Keep("lantern", "Lantern"));

            LinkData glow = kept.links.Values.Single();
            Assert.AreEqual(":button.isPressed", glow.from);
            Assert.AreEqual("top:light.on", glow.to);
            RuleData blink = kept.rules.Values.Single();
            Assert.AreEqual("", blink.when.Single().target);
            Assert.AreEqual("top", blink.actions[0].target);
            Assert.AreEqual("score", blink.actions[1].value);
        }

        [Test]
        public void APartIsKeptAsAnObject()
        {
            _document.Change("other", "Grab", data => data.behaviours["grabbable"] = new BehaviourData());
            string group = _document.Join(new[] { "lantern", "other" });

            ObjectData kept = Elsewhere(Keep(group + "/lantern", "Lantern"));

            Assert.AreEqual(2, kept.children.Count);
            Assert.AreEqual("top:light.on", kept.links.Values.Single().to);
            Assert.AreEqual("top", kept.rules.Values.Single().actions[0].target);
        }

        [Test]
        public void WhatItMakesNewOnesOfComesAlong()
        {
            string machine = Keep("machine", "Machine");

            string gem = _shelf.Templates.Keys.Single(id => id != machine);
            Assert.AreEqual(gem, Elsewhere(machine).behaviours["spawner"].settings.Value<string>("template"));
            Assert.AreEqual(Color.green, Elsewhere(gem).color);
            Assert.AreEqual(machine, _shelf.NeededBy(gem));
            Assert.IsNull(_shelf.NeededBy(machine));
        }

        [Test]
        public void SomethingThatMakesItselfIsKeptOnce()
        {
            string id = Keep("endless", "Endless");

            string inner = Elsewhere(id).behaviours["spawner"].settings.Value<string>("template");
            Assert.AreEqual(2, _shelf.Templates.Count);
            Assert.AreEqual(inner, Elsewhere(inner).behaviours["spawner"].settings.Value<string>("template"));
        }

        [Test]
        public void AKeptObjectCanBeChangedAndKeptAgain()
        {
            string first = Keep("lantern", "One");
            string placed = _document.AddFromTemplate(first, Vector3.zero, Vector3.zero);
            _document.Change(placed, "Paint", data => data.color = Color.blue);
            string second = Keep(placed, "Two");

            _shelf.Remove(first);

            Assert.AreEqual(Color.blue, Elsewhere(second).color);
            Assert.AreEqual(1, Elsewhere(second).rules.Count);
        }

        [Test]
        public void WhatIsTakenOffTheShelfStaysInTheOpenExperience()
        {
            string id = Keep("lantern", "Lantern");
            string placed = _document.AddFromTemplate(id, Vector3.zero, Vector3.zero);

            _shelf.Remove(id);

            Assert.IsFalse(_shelf.Templates.ContainsKey(id));
            Assert.IsFalse(_written.templates.ContainsKey(id));
            Assert.AreEqual(Color.red, _document.Read(placed).color);
            ExperienceData packed = TemplateUsage.Include(_shelf.Gone, TemplateUsage.Include(_shelf.Templates, _data, _resolver), _resolver);
            Assert.IsTrue(packed.templates.ContainsKey(id), "goes into the file");
        }

        [Test]
        public void RenamingChangesOnlyTheName()
        {
            string id = Keep("lantern", "Lantern");

            _shelf.Rename(id, "Lamp");

            Assert.AreEqual("Lamp", Elsewhere(id).name);
            Assert.AreEqual(Color.red, Elsewhere(id).color);
            Assert.AreEqual("Lamp", _written.templates[id].Value<string>("name"));
        }

        [Test]
        public void NothingChangesWhenTheFileCannotBeWritten()
        {
            var shelf = new PersonalShelf(new TemplateLibrary(), s_Platform, _ => throw new IOException("full"));

            Assert.Throws<IOException>(() => shelf.Keep("Lantern", _document.ReadAlone("lantern"), _resolver));

            Assert.IsEmpty(shelf.Templates);
        }

        [Test]
        public void TheFileReadsBackTheSame()
        {
            string id = Keep("lantern", "Lantern");

            var read = ExperienceJson.ParseFile<TemplateLibrary>(ExperienceJson.Write(_written));

            Assert.IsTrue(JToken.DeepEquals(_shelf.Templates[id], read.templates[id]));
        }

        [Test]
        public void TheShelfShowsThePlayersOwnOnlyOnce()
        {
            string id = Keep("lantern", "Lantern");
            _data.templates.Add(id, _shelf.Templates[id]);

            List<ObjectShelf.Section> sections = ObjectShelf.Build(s_Platform, new Dictionary<string, JObject>(), _data.templates, _shelf.Templates);

            Assert.AreEqual(1, sections.SelectMany(section => section.Items).Count(item => item.Template == id));
            Assert.AreEqual(id, sections.Single(section => section.Title == ObjectShelf.Mine).Items.Single().Template);
        }
    }
}
