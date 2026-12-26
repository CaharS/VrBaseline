using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;
using VrBaseline.Player;

namespace VrBaseline.Tests.Experiences
{
    public class RuleTests
    {
        sealed class FakePlayer : IRulePlayer
        {
            public readonly List<string> Calls = new List<string>();

            public void Bring(Vector3 position, Vector3 forward) => Calls.Add("bring");
            public void PutBack() => Calls.Add("back");
            public void Remember() => Calls.Add("remember");
            public void SetEdges(ViewEdges edges, float strength, float seconds) => Calls.Add($"edges {edges} {strength} {seconds}");
            public void SetFilter(ViewFilter filter, float strength, float seconds) => Calls.Add($"filter {filter} {strength} {seconds}");
            public void Vibrate(float strength, float seconds) => Calls.Add("vibrate");
            public void Finish(string words) => Calls.Add("finish " + words);
        }

        const string Objects = @"{
            'gate': { 'shape': 'Cube', 'behaviours': { 'pressable': {}, 'resource': { 'settings': { 'amount': 2, 'capacity': 10 } } } },
            'lamp': { 'shape': 'Cube', 'behaviours': { 'resource': { 'settings': { 'amount': 0, 'capacity': 100 } } } },
            'ball': { 'shape': 'Sphere', 'tags': ['ball'], 'position': [1, 2, 3] },
            'sign': { 'children': { 'words': { 'behaviours': { 'text': { 'settings': { 'text': 'Score', 'value': 'score' } } } } } } }";

        GameObject _root;
        RuleRunner _runner;
        FakePlayer _player;
        ObjectBuilder _builder;
        readonly Dictionary<string, ExperienceObject> _built = new Dictionary<string, ExperienceObject>();
        readonly List<string> _problems = new List<string>();
        float _time;
        int _frame;

        [SetUp]
        public void SetUp()
        {
            GameValues.Clear();
            _root = new GameObject("Root");
            _built.Clear();
            _problems.Clear();
            _time = 100f;
            _runner = _root.AddComponent<RuleRunner>();
            _runner.Stopped += (address, problem) => _problems.Add(address);
            _player = new FakePlayer();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            GameValues.Clear();
        }

        void Build(string objects = Objects)
        {
            var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
            var resolver = new TemplateResolver(new Dictionary<string, JObject>());
            _builder = new ObjectBuilder(resolver, palette, _root.transform) { Runner = _runner, RulePlayer = _player };
            foreach (JProperty entry in JObject.Parse(objects).Properties())
                _built.Add(entry.Name, _builder.Build(entry.Name, resolver.Resolve((JObject)entry.Value)));
            foreach (ExperienceObject built in _built.Values)
                built.gameObject.SetActive(true);
        }

        void Rule(string json, string key = "rule")
        {
            if (_builder == null || _built.Count == 0)
                Build();
            _builder.AddRule(":" + key, null, ExperienceJson.To<RuleData>(JObject.Parse(json)), path => ExperienceLoader.FindObject(_built, path), null);
        }

        // The first one lets everything wake up, the second connects.
        void Begin()
        {
            Advance(0f);
            Advance(0f);
        }

        void Advance(float seconds)
        {
            _time += seconds;
            _runner.Advance(_time, seconds, Time.frameCount + ++_frame);
        }

        void Press(string id, GameObject by = null) =>
            PortMap.Of(_built[id].Behaviours["pressable"]).EventOutputs["pressed"].Raise(new EventSignal(by != null ? by : _built[id].gameObject, Vector3.zero));

        static float Score => GameValues.Get("score").Value;

        [Test]
        public void AnEventAddsToANumberAndAWordShowsIt()
        {
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed' }], 'do': [{ 'kind': 'Value', 'value': 'score', 'number': 5 }] }");
            Begin();

            Press("gate");
            Press("gate");

            Assert.AreEqual(10f, Score);
        }

        [Test]
        public void OnlyWhatHasTheTagSetsItOff()
        {
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed', 'tags': ['ball'] }], 'do': [{ 'kind': 'Value', 'value': 'score' }] }");
            Begin();

            Press("gate", _built["lamp"].gameObject);
            Assert.AreEqual(0f, Score);
            Press("gate", _built["ball"].gameObject);
            Assert.AreEqual(1f, Score);
        }

        [Test]
        public void PlayerIsAnOwnTag()
        {
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed', 'tags': ['player'] }], 'do': [{ 'kind': 'Value', 'value': 'score' }] }");
            Begin();
            var hand = new GameObject("Hand") { layer = LayerMask.NameToLayer("Player") };
            hand.transform.SetParent(_root.transform);

            Press("gate", _built["ball"].gameObject);
            Assert.AreEqual(0f, Score);
            Press("gate", hand);
            Assert.AreEqual(1f, Score);
        }

        [TestCase(false, 4f, false)]
        [TestCase(true, 4f, true)]
        [TestCase(false, 6f, true)]
        public void ConditionsAreAllMetOrOneOfThem(bool any, float score, bool expected)
        {
            Rule(@"{ 'any': " + (any ? "true" : "false") + @", 'when': [{ 'target': 'gate', 'port': 'pressable.pressed' }],
                'if': [{ 'value': 'score', 'comparison': 'Above', 'number': 5 }, { 'target': 'gate', 'port': 'resource.amount', 'comparison': 'Is', 'number': 2 }],
                'do': [{ 'kind': 'Value', 'value': 'done' }] }");
            Begin();
            GameValues.Get("score").Set(score);

            Press("gate");

            Assert.AreEqual(expected ? 1f : 0f, GameValues.Get("done").Value);
        }

        [Test]
        public void ComparesWithAnotherNumberAndTakesIt()
        {
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed' }], 'if': [{ 'value': 'time', 'comparison': 'Below', 'than': 'best' }],
                'do': [{ 'kind': 'Value', 'value': 'best', 'change': 'SetTo', 'from': 'time' }] }");
            GameValues.Get("best").Set(30f);
            Begin();

            GameValues.Get("time").Set(40f);
            Press("gate");
            Assert.AreEqual(30f, GameValues.Get("best").Value);
            GameValues.Get("time").Set(20.5f);
            Press("gate");
            Assert.AreEqual(20.5f, GameValues.Get("best").Value);
        }

        [Test]
        public void ANumberSetsItOffOnceWhenItGetsThere()
        {
            Rule(@"{ 'when': [{ 'kind': 'Value', 'value': 'score', 'comparison': 'AtLeast', 'number': 3 }], 'do': [{ 'kind': 'Value', 'value': 'wins' }] }");
            Begin();

            for (int i = 1; i <= 5; i++)
                GameValues.Get("score").Set(i);
            Assert.AreEqual(1f, GameValues.Get("wins").Value);

            GameValues.Get("score").Set(0f);
            GameValues.Get("score").Set(3f);
            Assert.AreEqual(2f, GameValues.Get("wins").Value);
        }

        [Test]
        public void WhatHappensWhileEverythingWakesUpComesAfterTheStart()
        {
            Rule(@"{ 'when': [{ 'kind': 'Start' }], 'do': [{ 'kind': 'Value', 'value': 'score', 'change': 'SetTo', 'number': 100 }] }", "start");
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed' }], 'do': [{ 'kind': 'Value', 'value': 'score' }] }", "press");
            Advance(0f);
            Press("gate");
            Assert.AreEqual(0f, Score);

            Advance(0f);

            Assert.AreEqual(101f, Score);
        }

        [Test]
        public void NothingHappensForHowThingsAreAtTheBeginning()
        {
            Rule(@"{ 'when': [{ 'kind': 'Value', 'target': 'gate', 'port': 'resource.amount', 'comparison': 'AtLeast', 'number': 1 }], 'do': [{ 'kind': 'Value', 'value': 'score' }] }");
            Begin();
            Advance(1f);

            Assert.AreEqual(0f, Score);
        }

        [Test]
        public void TheRestComesAfterTheWait()
        {
            Rule(@"{ 'when': [{ 'kind': 'Start' }], 'do': [{ 'kind': 'Value', 'value': 'score' }, { 'kind': 'Wait', 'seconds': 2 }, { 'kind': 'Value', 'value': 'score', 'number': 10 }] }");
            Begin();
            Assert.AreEqual(1f, Score);

            Advance(1.5f);
            Assert.AreEqual(1f, Score);
            Advance(1f);
            Assert.AreEqual(11f, Score);
        }

        [Test]
        public void RepeatsAfterEveryInterval()
        {
            Rule(@"{ 'when': [{ 'kind': 'Every', 'seconds': 2 }], 'do': [{ 'kind': 'Value', 'value': 'score' }] }");
            Begin();

            for (int i = 0; i < 65; i++)
                Advance(0.1f);

            Assert.AreEqual(3f, Score);
        }

        [Test]
        public void AClockCountsAndStopsAtZero()
        {
            Rule(@"{ 'when': [{ 'kind': 'Start' }], 'do': [{ 'kind': 'Value', 'value': 'time', 'change': 'CountDown' }] }", "start");
            Rule(@"{ 'when': [{ 'kind': 'Value', 'value': 'time', 'comparison': 'AtMost', 'number': 0 }], 'do': [{ 'kind': 'Finish', 'text': 'Time is up' }] }", "over");
            GameValues.Get("time").Set(1f);
            Begin();

            Advance(0.6f);
            Assert.AreEqual(0.4f, GameValues.Get("time").Value, 1e-4f);
            Advance(0.6f);
            Advance(0.6f);

            Assert.AreEqual(0f, GameValues.Get("time").Value);
            CollectionAssert.AreEqual(new[] { "finish Time is up" }, _player.Calls);
        }

        [Test]
        public void TellsObjectsWhatToDo()
        {
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed' }], 'do': [{ 'target': 'lamp', 'port': 'resource.refill' }] }");
            Begin();

            Press("gate");

            Assert.AreEqual(100f, ((Resource)_built["lamp"].Behaviours["resource"]).Amount);
        }

        [Test]
        public void HidesShowsAndPutsBack()
        {
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed', 'tags': ['ball'] }], 'do': [{ 'kind': 'Hide', 'target': '@trigger' }] }", "hide");
            Rule(@"{ 'when': [{ 'kind': 'Value', 'value': 'score' }], 'do': [{ 'kind': 'PutBack', 'target': 'ball' }] }", "back");
            Begin();
            Transform ball = _built["ball"].transform;
            ball.localPosition = Vector3.zero;

            Press("gate", ball.Find(ObjectBuilder.ShapeName).gameObject);
            Assert.IsFalse(ball.gameObject.activeSelf);

            GameValues.Get("score").Set(1f);
            Assert.IsTrue(ball.gameObject.activeSelf);
            Assert.AreEqual(new Vector3(1f, 2f, 3f), ball.localPosition);
        }

        [Test]
        public void WhatHappensToThePlayerIsLeftToThePlayer()
        {
            Rule(@"{ 'when': [{ 'kind': 'Start' }], 'do': [{ 'kind': 'Move', 'target': '@player', 'to': 'lamp' }, { 'kind': 'PutBack', 'target': '@player' },
                { 'kind': 'Checkpoint', 'target': '@player' }, { 'kind': 'Vibrate' },
                { 'kind': 'Edges', 'target': '@player', 'edges': 'Toxic', 'strength': 1, 'lasts': 0 }, { 'kind': 'Filter', 'target': '@player', 'filter': 'XRay', 'strength': 1 }] }");
            Begin();

            CollectionAssert.AreEqual(new[] { "bring", "back", "remember", "vibrate", "edges Toxic 1 0", "filter XRay 1 3" }, _player.Calls);
        }

        [Test]
        public void AChainThatNeverEndsIsStopped()
        {
            Rule(@"{ 'when': [{ 'kind': 'Change', 'value': 'score' }], 'do': [{ 'kind': 'Value', 'value': 'score' }] }");
            Rule(@"{ 'when': [{ 'target': 'gate', 'port': 'pressable.pressed' }], 'do': [{ 'kind': 'Value', 'value': 'presses' }] }", "other");
            Begin();
            LogAssert.Expect(LogType.Warning, new Regex("sets itself off"));

            GameValues.Get("score").Set(1f);

            CollectionAssert.AreEqual(new[] { ":rule" }, _problems);
            Assert.LessOrEqual(Score, RuleRunner.LongestChain + 1);
            Press("gate");
            Assert.AreEqual(1f, GameValues.Get("presses").Value);
        }

        [Test]
        public void AFloodInOneFrameIsStopped()
        {
            // Each one sets off two: short chains, but far too many.
            Rule(@"{ 'when': [{ 'kind': 'Change', 'value': 'a' }], 'do': [{ 'kind': 'Value', 'value': 'b' }, { 'kind': 'Value', 'value': 'b' }] }", "a");
            Rule(@"{ 'when': [{ 'kind': 'Change', 'value': 'b' }], 'do': [{ 'kind': 'Value', 'value': 'a' }, { 'kind': 'Value', 'value': 'a' }] }", "b");
            Begin();
            LogAssert.ignoreFailingMessages = true;

            GameValues.Get("a").Set(1f);

            Assert.IsNotEmpty(_problems);
            Assert.Less(GameValues.Get("b").Value, RuleRunner.MostPerFrame * 2f);
        }

        [Test]
        public void ARuleAboutSomethingThatIsNotThereIsReported()
        {
            LogAssert.Expect(LogType.Warning, new Regex("there is no 'door'"));
            Rule(@"{ 'when': [{ 'target': 'door', 'port': 'mover.moving' }], 'do': [{ 'kind': 'Finish' }] }");

            CollectionAssert.AreEqual(new[] { ":rule" }, _problems);
            Assert.AreEqual(0, _runner.Count);
        }

        [Test]
        public void PicksOneOfThemAndNeverTheSameTwice()
        {
            Rule(@"{ 'random': true, 'when': [{ 'target': 'gate', 'port': 'pressable.pressed' }],
                'do': [{ 'kind': 'Value', 'value': 'a' }, { 'kind': 'Value', 'value': 'b' }, { 'kind': 'Value', 'value': 'c' }] }");
            Begin();
            string last = "";
            for (int i = 0; i < 60; i++)
            {
                var before = new[] { "a", "b", "c" }.ToDictionary(name => name, name => GameValues.Get(name).Value);
                Press("gate");
                string picked = before.Keys.Single(name => GameValues.Get(name).Value > before[name]);
                Assert.AreNotEqual(last, picked);
                last = picked;
            }
            Assert.Greater(Mathf.Min(GameValues.Get("a").Value, GameValues.Get("b").Value, GameValues.Get("c").Value), 5f);
        }

        [Test]
        public void ATemplateBringsItsRulesAlong()
        {
            Build(@"{ 'bell': { 'behaviours': { 'pressable': {} }, 'children': { 'light': { 'shape': 'Cube' } },
                'rules': { 'ring': { 'when': [{ 'port': 'pressable.pressed' }], 'do': [{ 'kind': 'Hide', 'target': 'light' }] } } } }");
            _builder.StartRules(null);
            Begin();

            Press("bell");

            Assert.IsFalse(_built["bell"].Parts["light"].gameObject.activeSelf);
        }

        [Test]
        public void EveryOtherNumberSetsItOff()
        {
            Build();
            Rule("{ 'when': [{ 'kind': 'Change', 'value': 'score' }], 'do': [{ 'kind': 'Value', 'value': 'changes' }] }");
            Begin();

            GameValues.Get("score").Set(5f);
            Advance(0.1f);
            GameValues.Get("score").Set(5f);
            Advance(0.1f);
            GameValues.Get("score").Set(2f);
            Advance(0.1f);

            Assert.AreEqual(2f, GameValues.Get("changes").Value);
        }

        [Test]
        public void FilesOnlySayWhatIsNotUsual()
        {
            const string json = @"{ 'when': [{ 'target': 'goal', 'port': 'area.entered', 'tags': ['ball'] }], 'if': [{ 'value': 'score', 'comparison': 'Below', 'number': 5.0 }],
                'do': [{ 'target': 'goal', 'port': 'confetti.play' }, { 'kind': 'Value', 'value': 'score' }, { 'kind': 'Paint', 'target': '@trigger', 'color': '#00FF00' }] }";
            RuleData rule = ExperienceJson.To<RuleData>(JObject.Parse(json));

            JObject written = ExperienceJson.From(rule);

            foreach (JProperty property in JObject.Parse(json).Properties())
                Assert.IsTrue(JToken.DeepEquals(Sorted(property.Value), Sorted(written[property.Name])), $"{property.Name}: {written[property.Name]}");
            Assert.AreEqual(Color.green, ExperienceJson.To<RuleData>(written).actions[2].color);
            Assert.IsNull(written["Steps"]);
        }

        static JToken Sorted(JToken token) =>
            token is JArray list ? new JArray(list.Select(Sorted)) : token is JObject step ? new JObject(step.Properties().OrderBy(property => property.Name)) : token;
    }
}
