using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Tests.Authoring
{
    public class RuleCardTests
    {
        const string File = @"{ 'format': 1, 'name': 'Test',
            'objects': {
                'goal': { 'name': 'Goal', 'behaviours': { 'area': { 'settings': { 'tags': ['ball'] } } }, 'children': { 'party': { 'behaviours': { 'confetti': {} } } } },
                'wall': { 'name': 'Wall', 'shape': 'Cube', 'behaviours': { 'hit': {}, 'resource': {} } },
                'door': { 'name': 'Door', 'shape': 'Cube', 'behaviours': { 'pressable': {} }, 'children': { 'lock': { 'shape': 'Cube', 'behaviours': { 'light': {} } } },
                    'rules': { 'knock': { 'when': [{ 'port': 'pressable.pressed' }], 'do': [{ 'target': 'lock', 'port': 'light.play' }, { 'kind': 'Value', 'value': 'score' }] } } },
                'ball': { 'name': 'Ball', 'shape': 'Sphere', 'behaviours': { 'physical': {} } } },
            'values': { 'score': {} } }";

        ExperienceDocument _document;
        RuleText _text;

        [SetUp]
        public void SetUp()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(File);
            _document = new ExperienceDocument(data, new TemplateResolver(data.templates));
            _text = new RuleText(id => _document.Data.objects.ContainsKey(id) ? _document.Read(id) : null, _document.NameOf);
        }

        static T Step<T>(string json) where T : new() => ExperienceJson.ParseFile<T>(json);

        [TestCase("{ 'target': 'goal', 'port': 'area.entered' }", "Goal gets ball in it")]
        [TestCase("{ 'target': 'goal', 'port': 'area.entered', 'tags': ['stone', 'player'] }", "Goal gets stone or player in it")]
        [TestCase("{ 'target': 'wall', 'port': 'hit.hit' }", "Wall is hit by something")]
        [TestCase("{ 'target': 'door', 'port': 'pressable.pressed', 'tags': ['player'] }", "Door is pressed by player")]
        [TestCase("{ 'kind': 'Start' }", "the game starts")]
        [TestCase("{ 'kind': 'Every', 'seconds': 2.5 }", "2.5 seconds pass, again and again")]
        [TestCase("{ 'kind': 'Value', 'value': 'score', 'number': 10 }", "score is at least 10")]
        [TestCase("{ 'kind': 'Change', 'value': 'score' }", "score changes")]
        [TestCase("{ 'target': 'gone', 'port': 'hit.hit' }", "gone hit.hit")]
        public void TriggersReadLikeASentence(string json, string words) => Assert.AreEqual(words, _text.Say(":rule", Step<TriggerData>(json)));

        [TestCase("{ 'value': 'score', 'comparison': 'IsNot', 'number': 3 }", "score is not 3")]
        [TestCase("{ 'value': 'score', 'comparison': 'Below', 'than': 'best' }", "score is below best")]
        [TestCase("{ 'target': 'wall', 'port': 'object.visible', 'comparison': 'Is' }", "Wall is there")]
        [TestCase("{ 'target': 'wall', 'port': 'object.visible', 'comparison': 'Is', 'number': 0 }", "Wall is not there")]
        [TestCase("{ 'kind': 'Chance', 'chance': 20 }", "by chance, 20%")]
        public void ConditionsReadLikeASentence(string json, string words) => Assert.AreEqual(words, _text.Say(":rule", Step<ConditionData>(json)));

        [TestCase("{ 'target': 'goal/party', 'port': 'confetti.play' }", "Goal / party throws confetti")]
        [TestCase("{ 'kind': 'Value', 'value': 'score' }", "score + 1")]
        [TestCase("{ 'kind': 'Value', 'value': 'score', 'number': -5 }", "score - 5")]
        [TestCase("{ 'kind': 'Value', 'value': 'best', 'change': 'SetTo', 'from': 'score' }", "best = score")]
        [TestCase("{ 'kind': 'Hide', 'target': '@trigger' }", "what set it off disappears")]
        [TestCase("{ 'kind': 'Move', 'target': '@player', 'to': 'wall' }", "the player goes to Wall")]
        [TestCase("{ 'kind': 'Wait' }", "wait 1 second")]
        [TestCase("{ 'kind': 'Edges', 'target': '@player', 'lasts': 2 }", "the player sees blood at the edges for 2 seconds")]
        [TestCase("{ 'kind': 'Edges', 'target': '@player', 'edges': 'None' }", "the edges of the view get clear")]
        [TestCase("{ 'kind': 'Filter', 'target': '@player', 'lasts': 0 }", "the player sees with night vision")]
        [TestCase("{ 'kind': 'Finish', 'text': 'You win' }", "the game ends: \"You win\"")]
        public void ActionsReadLikeASentence(string json, string words) => Assert.AreEqual(words, _text.Say(":rule", Step<ActionData>(json)));

        [Test]
        public void ARuleOfAnObjectSpeaksOfThatObject()
        {
            RuleData rule = _document.ReadRule("door:knock");

            Assert.AreEqual("When Door is pressed", _text.When("door:knock", rule));
            Assert.AreEqual("Door / lock goes on or off, score + 1", _text.Do("door:knock", rule));
        }

        [Test]
        public void ACopyForTheExperienceIsAboutTheSameObjects()
        {
            RuleData copy = RuleEdits.Detached(_document.ReadRule("door:knock"), "door");

            Assert.AreEqual("door", copy.when.Single().target);
            CollectionAssert.AreEqual(new[] { "door/lock", "" }, copy.actions.Select(action => action.target));
        }

        [Test]
        public void WhatWasPointedAtIsOfferedFirst()
        {
            ObjectData door = _document.Read("door");

            Assert.AreEqual("light.play", RuleOffers.Actions(door, "lock")[0].Step.port);
            Assert.AreEqual("lock", RuleOffers.Actions(door, "lock")[0].Step.target);
            Assert.AreEqual("is pressed", RuleOffers.Triggers(door, "")[0].Label);
        }

        [Test]
        public void OnlyWhatIsMissingBringsABehaviourAlong()
        {
            List<RuleOffers.Offer> offers = RuleOffers.Triggers(_document.Read("wall"), "");

            Assert.IsNull(offers.Single(offer => offer.Step.port == "hit.hit").Missing);
            Assert.AreEqual("gaze", offers.First(offer => offer.Label == "is looked at").Missing.Id);
            // It could only be used in a hand.
            Assert.IsFalse(offers.Any(offer => offer.Step.port.StartsWith("usable")));
        }

        [Test]
        public void OnlyLooseThingsCanBePushed()
        {
            bool CanPush(string id) => RuleOffers.Actions(_document.Read(id), "").Any(offer => ((ActionData)offer.Step).kind == ActionKind.Push);

            Assert.IsTrue(CanPush("ball"));
            Assert.IsFalse(CanPush("wall"));
        }

        // What can be chosen on a card has to work in the game.
        [Test]
        public void EverythingOnOfferCanBeBuilt()
        {
            var root = new GameObject("Root");
            try
            {
                var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
                var builder = new ObjectBuilder(new TemplateResolver(_document.Data.templates), palette, root.transform);
                foreach (string id in _document.Data.objects.Keys)
                {
                    ObjectData data = _document.Read(id);
                    ExperienceObject built = builder.Build(id, data);
                    var rules = new RuleBuilder(built.FindPart, null);
                    var rule = new RuleData
                    {
                        when = RuleOffers.Triggers(data, "").Where(offer => offer.Missing == null).Select(offer => (TriggerData)offer.Step).ToArray(),
                        conditions = RuleOffers.Conditions(data, "").Select(offer => (ConditionData)offer.Step).ToArray(),
                        actions = RuleOffers.Actions(data, "").Where(offer => offer.Missing == null).Select(offer => (ActionData)offer.Step).ToArray(),
                    };
                    Assert.DoesNotThrow(() => rules.Build(id + ":all", built.gameObject, rule), id);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void ALineHasOnlyTheSettingsThatMeanSomething()
        {
            string Names(RuleStep step, bool brings = false, bool isSwitch = false) => string.Join(" ", RuleFields.Of(step, brings, isSwitch).Select(field => field.Name));

            Assert.AreEqual("", Names(new TriggerData()));
            Assert.AreEqual("tags", Names(new TriggerData(), true));
            Assert.AreEqual("comparison number", Names(new TriggerData { kind = TriggerKind.Value }));
            Assert.AreEqual("", Names(new ConditionData(), false, true));
            Assert.AreEqual("change", Names(new ActionData { kind = ActionKind.Value, change = ValueChange.Stop }));
            Assert.AreSame(RuleFields.Of(new TriggerData(), true, false)[0], RuleFields.Of(new TriggerData(), true, false)[0]);
        }
    }
}
