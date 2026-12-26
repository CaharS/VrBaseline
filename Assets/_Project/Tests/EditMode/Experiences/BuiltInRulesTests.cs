using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;
using VrBaseline.Player;

namespace VrBaseline.Tests.Experiences
{
    // Plays the rules of the built-in experiences: something happens to an object, and the game goes on as it should.
    public class BuiltInRulesTests
    {
        readonly Dictionary<string, ExperienceObject> _built = new Dictionary<string, ExperienceObject>();
        readonly List<string> _problems = new List<string>();
        GameObject _root;
        RuleRunner _runner;
        ExperienceData _data;
        float _time;
        int _frame;

        [SetUp]
        public void SetUp()
        {
            GameValues.Clear();
            _root = new GameObject("Root");
            _runner = _root.AddComponent<RuleRunner>();
            _runner.Stopped += (address, problem) => _problems.Add(address + " " + problem);
            _built.Clear();
            _problems.Clear();
            _time = 100f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            GameValues.Clear();
        }

        static string Read(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));

        void Open(string name)
        {
            _data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile(name)));
            Dictionary<string, JObject> templates = ExperienceJson.ParseFile<TemplateLibrary>(Read(ContentFiles.PlatformTemplates)).templates;
            var resolver = new TemplateResolver(_data.templates, templates);
            var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
            var builder = new ObjectBuilder(resolver, palette, _root.transform) { Runner = _runner };
            foreach (KeyValuePair<string, GameValueData> value in _data.values)
                GameValues.Get(value.Key).Set(value.Value.start);

            // Only what rules are about; the scenery would only take time.
            var about = new HashSet<string>(_data.rules.Values.SelectMany(rule => rule.Steps)
                .SelectMany(step => new[] { step.target, (step as ActionData)?.to }).Where(target => !string.IsNullOrEmpty(target) && RuleTargets.IsObject(target))
                .Select(ExperienceDocument.ObjectOf));
            foreach (string id in about)
            {
                _built.Add(id, builder.Build(id, resolver.Resolve(_data.objects[id])));
                _built[id].gameObject.SetActive(true);
            }
            builder.StartRules(null);
            foreach (KeyValuePair<string, RuleData> rule in _data.rules)
            {
                Assert.DoesNotThrow(() => new RuleBuilder(Find, null).Build(":" + rule.Key, null, rule.Value), rule.Key);
                // Effects only wake up while playing.
                rule.Value.actions = rule.Value.actions.Where(action => action.kind != ActionKind.Do).ToArray();
                builder.AddRule(":" + rule.Key, null, rule.Value, Find, null);
            }
            CollectionAssert.IsEmpty(_problems);
            Advance(0f);
            Advance(0f);
        }

        ExperienceObject Find(string path) => ExperienceLoader.FindObject(_built, path);

        void Advance(float seconds)
        {
            _time += seconds;
            _runner.Advance(_time, seconds, Time.frameCount + ++_frame);
        }

        void Happens(string port)
        {
            int colon = port.IndexOf(':');
            int dot = port.LastIndexOf('.');
            ExperienceObject target = Find(port.Substring(0, colon));
            PortMap.Of(target.Behaviours[port.Substring(colon + 1, dot - colon - 1)]).EventOutputs[port.Substring(dot + 1)].Raise(new EventSignal(target.gameObject, Vector3.zero));
        }

        static float Value(string name) => GameValues.Get(name).Value;

        bool IsShown(string path) => Find(path).gameObject.activeSelf;

        static readonly string[] s_Medals = { "gold", "silver", "bronze", "none" };

        [TestCase(0, "none")]
        [TestCase(4, "bronze")]
        [TestCase(8, "silver")]
        [TestCase(14, "gold")]
        public void TheRangeCountsForAMinuteAndGivesAMedal(int farHits, string medal)
        {
            Open("shooting-range");
            Happens("start:pressable.pressed");
            Assert.AreEqual(60f, Value("time"));
            Assert.IsTrue(IsShown("gallery") && IsShown("barrel-1") && IsShown("barrel-2"));
            Assert.IsFalse(IsShown("warm-up"));

            for (int i = 0; i < farHits; i++)
                Happens($"gallery/far-{i % 3 + 1}:consumer.used");
            Assert.AreEqual(farHits * 50f, Value("score"));
            Advance(59f);
            Assert.IsTrue(IsShown("gallery"));
            Advance(2f);

            Assert.IsFalse(IsShown("gallery") || IsShown("barrel-1") || IsShown("barrel-2"));
            Assert.IsTrue(IsShown("warm-up"));
            CollectionAssert.AreEqual(new[] { medal }, s_Medals.Where(IsShown));

            Happens("start:pressable.pressed");
            Assert.AreEqual(0f, Value("score"));
            CollectionAssert.IsEmpty(s_Medals.Where(IsShown));
            Advance(61f);
            CollectionAssert.AreEqual(new[] { "none" }, s_Medals.Where(IsShown));
        }

        [Test]
        public void EveryTargetOfTheRangeCounts()
        {
            Open("shooting-range");
            Happens("start:pressable.pressed");

            float score = 0f;
            foreach ((string row, int count, float points) in new[] { ("near", 4, 10f), ("middle", 3, 25f), ("far", 3, 50f) })
            {
                for (int i = 1; i <= count; i++)
                {
                    Happens($"gallery/{row}-{i}:consumer.used");
                    Assert.AreEqual(score += points, Value("score"), row + i);
                }
            }
            Assert.AreEqual(10, _data.objects["gallery"]["children"].Count());
            foreach (string barrel in new[] { "barrel-1", "barrel-2" })
            {
                Happens(barrel + ":explosion.exploded");
                Assert.AreEqual(score += 25f, Value("score"), barrel);
            }
        }

        // From the drawer to the open air: every step brings the next one within reach.
        [Test]
        public void TheEscapeRoomCanBeSolved()
        {
            Open("escape-room");
            foreach (string id in new[] { "key", "fuse-blue", "fuse-orange", "fuse-white", "exit-light", "result", "hint-2", "hint-3", "hint-4" })
            {
                Assert.IsFalse(_data.objects[id].SelectToken("behaviours.visibility.settings.visibleAtStart").Value<bool>(), id);
                RuleObjects.Show(Find(id), false);
            }

            Happens("valve-1:mechanism.reachedMax");
            Assert.IsFalse(IsShown("key"));
            Happens("valve-2:mechanism.reachedMax");
            Assert.IsTrue(IsShown("key") && IsShown("hint-2"));
            Assert.IsFalse(IsShown("hint-1"));

            Happens("key-lock:socket.inserted");
            Assert.IsTrue(IsShown("fuse-blue") && IsShown("fuse-orange") && IsShown("fuse-white") && IsShown("hint-3"));
            Assert.IsFalse(IsShown("hint-2"));

            Happens("slot-blue:socket.inserted");
            Happens("slot-orange:socket.inserted");
            Happens("main-switch:mechanism.reachedMin");
            Assert.IsFalse(IsShown("exit-light"), "One fuse is missing.");
            Happens("slot-white:socket.inserted");
            Happens("main-switch:mechanism.reachedMin");
            Assert.IsTrue(IsShown("exit-light") && IsShown("hint-4"));
            Assert.AreEqual(1f, Value("power"));
            float down = _data.rules["power"].actions.Single(action => action.port == "mechanism.target").number;
            Assert.AreEqual(-42f, Mechanism.Denormalize(down, -42f, 42f), "The switch stays all the way down.");

            Advance(30f);
            Happens("finish:pressable.pressed");
            float time = Value("time");
            Advance(5f);
            Assert.IsTrue(IsShown("result"));
            Assert.GreaterOrEqual(time, 30f);
            Assert.AreEqual(time, Value("time"));
        }

        [Test]
        public void TheMuseumShowsRulesThatWork()
        {
            Open("museum");
            Happens("count:pressable.pressed");
            Happens("count:pressable.pressed");
            Advance(2f);
            Assert.AreEqual(2f, Value("presses"));
            Happens("count:pressable.pressed");
            Assert.AreEqual(3f, Value("presses"));
            Advance(2f);
            Assert.AreEqual(0f, Value("presses"), "The third press starts over.");

            // Every edge effect and every filter has its turn.
            ActionData[] looks = _data.rules["view"].actions;
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(ViewEdges)).Cast<ViewEdges>().Where(edges => edges != ViewEdges.None),
                looks.Where(look => look.kind == ActionKind.Edges).Select(look => look.edges));
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(ViewFilter)).Cast<ViewFilter>().Where(filter => filter != ViewFilter.None),
                looks.Where(look => look.kind == ActionKind.Filter).Select(look => look.filter));
        }

        [Test]
        public void TheDroneRacesAgainstItsBestTime()
        {
            Open("little-drone");
            void Fly(float seconds)
            {
                Happens("drone:vehicle-body.entered");
                Advance(3f);
                Assert.AreEqual(0f, Value("time"), "The clock waits for the first gate.");
                Happens("gate-1:area.entered");
                Advance(seconds);
                Happens("gate-11:area.entered");
                Advance(4f);
                Assert.AreEqual(seconds, Value("time"), 0.01f);
            }

            Fly(40f);
            Assert.AreEqual(40f, Value("best"), 0.01f);
            Fly(50f);
            Assert.AreEqual(40f, Value("best"), 0.01f);
            Fly(35f);
            Assert.AreEqual(35f, Value("best"), 0.01f);
        }

        [Test]
        public void TheRallyCountsItsLaps()
        {
            Open("tabletop-rally");
            Happens("car:vehicle-body.entered");
            Advance(30f);
            Happens("gate-9:area.entered");
            Assert.AreEqual(2f, Value("lap"));
            Assert.AreEqual(0f, Value("time"));
            Advance(25f);
            Happens("gate-9:area.entered");
            Advance(28f);
            Happens("gate-9:area.entered");

            Assert.AreEqual(4f, Value("lap"));
            Assert.AreEqual(25f, Value("best"), 0.01f);
            Happens("car:vehicle-body.entered");
            Assert.AreEqual(1f, Value("lap"));
            Assert.AreEqual(25f, Value("best"), 0.01f);
        }
    }
}
