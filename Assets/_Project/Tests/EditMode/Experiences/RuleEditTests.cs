using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Tests.Experiences
{
    public class RuleEditTests
    {
        const string File = @"{ 'format': 1, 'name': 'Test',
            'templates': { 'door': { 'shape': 'Cube', 'behaviours': { 'pressable': {} }, 'rules': { 'knock': { 'when': [{ 'port': 'pressable.pressed' }], 'do': [{ 'kind': 'Hide' }] } } } },
            'objects': { 'target': { 'shape': 'Cube' }, 'other': { 'shape': 'Cube' }, 'door': { 'template': 'door' } },
            'rules': {
                'hit': { 'when': [{ 'target': 'target', 'port': 'hit.hit' }, { 'target': 'other', 'port': 'hit.hit' }], 'do': [{ 'kind': 'Value', 'value': 'score', 'number': 10 }] },
                'fall': { 'when': [{ 'target': 'target', 'port': 'hit.hit' }], 'do': [{ 'kind': 'Hide', 'target': 'target' }, { 'kind': 'Show', 'target': 'other' }] } },
            'values': { 'score': { 'start': 3 } } }";

        static ExperienceDocument Open()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(File);
            return new ExperienceDocument(data, new TemplateResolver(data.templates));
        }

        [Test]
        public void DeletedObjectsAreTakenOutOfTheRules()
        {
            ExperienceDocument document = Open();

            document.Delete(new[] { "target" });

            Assert.AreEqual("other", document.Data.rules["hit"].when.Single().target);
            Assert.IsFalse(document.Data.rules.ContainsKey("fall"));
            document.Undo();
            Assert.AreEqual(2, document.Data.rules["hit"].when.Length);
            Assert.AreEqual(2, document.Data.rules["fall"].actions.Length);
        }

        [Test]
        public void CopiesSetOffTheSameRuleOrOneOfTheirOwn()
        {
            ExperienceDocument document = Open();

            string copy = document.Duplicate(new[] { "target" }, Vector3.right).Single();

            CollectionAssert.AreEqual(new[] { "target", "other", copy }, document.Data.rules["hit"].when.Select(trigger => trigger.target));
            RuleData own = document.Data.rules["fall-2"];
            Assert.AreEqual(copy, own.when.Single().target);
            CollectionAssert.AreEqual(new[] { copy, "other" }, own.actions.Select(action => action.target));
        }

        [Test]
        public void ARuleOfATemplateIsChangedOnTheObjectOnly()
        {
            ExperienceDocument document = Open();
            Assert.AreEqual(ActionKind.Hide, document.ReadRule("door:knock").actions.Single().kind);

            document.ChangeRule("door:knock", "Change", rule => rule.actions = new[] { new ActionData { kind = ActionKind.Vibrate } });

            Assert.AreEqual(ActionKind.Vibrate, document.ReadRule("door:knock").actions.Single().kind);
            Assert.IsNotNull(document.Data.objects["door"]["rules"]["knock"]["do"]);
            Assert.IsNull(document.Data.objects["door"]["rules"]["knock"]["when"]);
            document.RemoveRule("door:knock");
            Assert.IsFalse(document.ReadRule("door:knock").enabled);
        }

        [Test]
        public void RulesAndNumbersAreStepsToUndo()
        {
            ExperienceDocument document = Open();

            string address = document.AddRule(new RuleData { name = "New" });
            document.ChangeRule(address, "Change", rule => rule.any = true);
            document.SetValue("lives", 3f);
            document.SetValue("score", 0f);

            Assert.IsTrue(document.ReadRule(address).any);
            Assert.AreEqual(3f, document.Data.values["lives"].start);
            document.Undo();
            Assert.AreEqual(3f, document.Data.values["score"].start);
            document.Undo();
            Assert.IsFalse(document.Data.values.ContainsKey("lives"));
            document.Undo();
            Assert.IsFalse(document.ReadRule(address).any);
            document.Undo();
            Assert.IsNull(document.ReadRule(address));
        }

        [Test]
        public void RulesTravelWithTheFile()
        {
            var data = ExperienceJson.ParseFile<ExperienceData>(File);

            var again = ExperienceJson.ParseFile<ExperienceData>(ExperienceJson.Write(TemplateUsage.Include(new Dictionary<string, JObject>(), data, new TemplateResolver(data.templates))));

            Assert.AreEqual(2, again.rules.Count);
            Assert.AreEqual(3f, again.values["score"].start);
            Assert.AreEqual(10f, again.rules["hit"].actions.Single().number);
        }
    }
}
