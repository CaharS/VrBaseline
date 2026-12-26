using System.Linq;
using NUnit.Framework;
using VrBaseline.Authoring;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Authoring
{
    public class LinkTests
    {
        const string File = @"{ 'format': 1, 'name': 'Test',
            'templates': { 'lamp': { 'name': 'Lamp', 'shape': 'Cube', 'behaviours': { 'light': {} }, 'children': { 'knob': { 'shape': 'Cube', 'behaviours': { 'mechanism': {} } } },
                'links': { 'dim': { 'from': 'knob:mechanism.value', 'to': ':light.intensity' } } } },
            'objects': { 'lamp': { 'template': 'lamp' }, 'lever': { 'name': 'Lever', 'shape': 'Cube', 'behaviours': { 'mechanism': {} } }, 'block': { 'name': 'Block', 'shape': 'Cube' },
                'car': { 'name': 'Car', 'shape': 'Cube', 'behaviours': { 'vehicle': {} } } } }";

        ExperienceDocument _document;
        RuleText _text;

        [SetUp]
        public void SetUp()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(File);
            _document = new ExperienceDocument(data, new TemplateResolver(data.templates));
            _text = new RuleText(id => _document.Data.objects.ContainsKey(id) ? _document.Read(id) : null, _document.NameOf);
        }

        [Test]
        public void LinksAreStepsToUndo()
        {
            string address = _document.AddLink(new LinkData { from = "lever:mechanism.value", to = "lamp:light.intensity" });
            _document.ChangeLink(address, "Change link", link => link.scale = 2f);

            Assert.AreEqual(2f, _document.ReadLink(address).scale);
            _document.Undo();
            Assert.AreEqual(1f, _document.ReadLink(address).scale);
            _document.RemoveLink(address);
            Assert.IsNull(_document.ReadLink(address));
            _document.Undo();
            _document.Undo();
            Assert.IsEmpty(_document.Data.links);
        }

        [Test]
        public void ALinkOfATemplateIsChangedOnTheObjectOnly()
        {
            _document.ChangeLink("lamp:dim", "Change link", link => link.offset = 0.5f);

            Assert.AreEqual(0.5f, _document.ReadLink("lamp:dim").offset);
            Assert.IsTrue(_document.ReadInherited("lamp").links.ContainsKey("dim"));
            Assert.AreEqual("{\"dim\":{\"offset\":0.5}}", _document.Data.objects["lamp"]["links"].ToString(Newtonsoft.Json.Formatting.None));
            _document.RemoveLink("lamp:dim");
            Assert.IsFalse(_document.ReadLink("lamp:dim").enabled, "what a template brings is only switched off");
        }

        [Test]
        public void BothEndsAreSaidInWords()
        {
            Assert.AreEqual("Lever: how far it is", _text.Say(":", "lever:mechanism.value", false));
            Assert.AreEqual("Lamp: how bright it is", _text.Say(":", "lamp:light.intensity", true));
            Assert.AreEqual("Lamp / knob: how far it is", _text.Say("lamp:dim", "knob:mechanism.value", false));
            Assert.AreEqual("Lamp: how bright it is", _text.Say("lamp:dim", ":light.intensity", true));
            Assert.AreEqual("Car: turns", _text.Say(":", "car:vehicle.turn", true), "no rule needs it, but links do");
            Assert.IsNull(_text.PortOf(":", "lever:light.intensity", true));
        }

        [Test]
        public void WhatHasNoNumberGetsABehaviourForIt()
        {
            RuleOffers.Offer light = RuleOffers.Values(_document.Read("block"), "", true).First(offer => offer.Step.port == "light.intensity");
            Assert.AreEqual("light", light.Missing.Id);

            RuleOffers.Offer own = RuleOffers.Values(_document.Read("lamp"), "", true).First(offer => offer.Step.port == "light.intensity");
            Assert.IsNull(own.Missing);
        }

        [Test]
        public void ThePartThatWasPointedAtComesFirst()
        {
            RuleOffers.Offer first = RuleOffers.Values(_document.Read("lamp"), "knob", false)[0];

            Assert.AreEqual("knob", first.Step.target);
            Assert.AreEqual("mechanism.value", first.Step.port);
        }

        [Test]
        public void EveryNumberHasANameForLinks()
        {
            foreach (BehaviourDefinition definition in BehaviourCatalog.All)
            {
                foreach (PortInfo port in definition.Ports.Where(port => !port.IsEvent))
                {
                    Assert.IsNotNull(port.LinkLabel, $"{definition.Id}.{port.Name}");
                    Assert.LessOrEqual(port.LinkLabel.Length, 40, $"{definition.Id}.{port.Name}");
                }
            }
        }
    }
}
