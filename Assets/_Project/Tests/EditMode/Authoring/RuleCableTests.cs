using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Tests.Authoring
{
    public class RuleCableTests
    {
        const string File = @"{ 'format': 1, 'name': 'Test',
            'objects': {
                'left': { 'shape': 'Cube', 'position': [-1, 0, 4] },
                'right': { 'shape': 'Cube', 'position': [1, 0, 4], 'children': { 'top': { 'shape': 'Cube', 'position': [0, 1, 0] } } },
                'far': { 'shape': 'Cube', 'position': [1, 0, 20] } },
            'rules': {
                'near': { 'when': [{ 'target': 'left', 'port': 'hit.hit' }], 'do': [{ 'kind': 'Hide', 'target': 'right' }, { 'kind': 'Value', 'value': 'score' }] },
                'away': { 'when': [{ 'target': 'far', 'port': 'hit.hit' }], 'do': [{ 'kind': 'Hide', 'target': 'right/top' }] },
                'alone': { 'when': [{ 'target': 'left', 'port': 'hit.hit' }], 'do': [{ 'kind': 'Hide', 'target': 'left' }] },
                'gone': { 'when': [{ 'target': 'left', 'port': 'hit.hit' }], 'do': [{ 'kind': 'Hide', 'target': 'nothing' }] } } }";

        static readonly Dictionary<string, string> s_NoProblems = new Dictionary<string, string>();

        readonly Dictionary<string, ExperienceObject> _objects = new Dictionary<string, ExperienceObject>();
        GameObject _root;
        ExperienceData _data;
        RuleCables _cables;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root");
            _data = ExperienceJson.ParseFile<ExperienceData>(File);
            var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
            var resolver = new TemplateResolver(_data.templates);
            var builder = new ObjectBuilder(resolver, palette, _root.transform);
            _objects.Clear();
            foreach (var entry in _data.objects)
            {
                ObjectData data = resolver.Resolve(entry.Value);
                ExperienceObject built = builder.Build(entry.Key, data);
                built.transform.localPosition = data.position;
                built.gameObject.SetActive(true);
                _objects.Add(entry.Key, built);
            }
            _cables = new RuleCables();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        void Show(string[] ids, string open = null, string selected = null)
        {
            _cables.Show(_data.rules, s_NoProblems, ids, open, selected);
            _cables.Place(_objects, Vector3.zero);
        }

        [Test]
        public void LinksAreCablesToo()
        {
            var links = new Dictionary<string, LinkData>
            {
                { "near", new LinkData { from = "left:mechanism.value", to = "right/top:light.intensity" } },
                { "inside", new LinkData { from = "right:mechanism.value", to = "right/top:light.intensity" } },
            };
            _cables.Show(links, new[] { "right" }, null, "right");
            _cables.Place(_objects, Vector3.zero);

            Assert.AreEqual(":near", Aim(new Vector3(-1f, 0f, 4f)));
            Assert.AreEqual("right", _cables.PlugPath);

            _cables.Show(links, new[] { "far" }, null, "far");
            _cables.Place(_objects, Vector3.zero);
            Assert.IsNull(Aim(new Vector3(-1f, 0f, 4f)), "only those of the selected object can be pressed");
        }

        string Aim(Vector3 at, float before = float.MaxValue) => _cables.FindCable(new Ray(Vector3.zero, at.normalized), 0.02f, before, Vector3.zero, out _);

        // From the middle of the left one to that of the right one with its top; the cable hangs over the line between them.
        static readonly Vector3 s_Middle = new Vector3(0f, 0.62f, 4f);

        [Test]
        public void ACableIsFoundWhereItHangs()
        {
            Show(new string[0]);

            Assert.AreEqual(":near", Aim(s_Middle));
            Assert.IsNull(Aim(new Vector3(0f, 0f, 4f)));
            Assert.IsNull(Aim(s_Middle, 3f), "Something stands in front of it.");
        }

        [Test]
        public void OnlyTheCablesOfWhatIsSelectedCanBePressed()
        {
            Show(new[] { "far" });
            Assert.IsNull(Aim(s_Middle));

            Show(new[] { "right" });
            Assert.AreEqual(":near", Aim(s_Middle));

            Show(new string[0]);
            Assert.AreEqual(":near", Aim(s_Middle), "With nothing selected every one can be.");

            Show(new[] { "right" }, ":away");
            Assert.IsNull(Aim(s_Middle), "The card of another rule is open.");
        }

        [Test]
        public void ThePlugIsOnlyThereForOneSelectedObject()
        {
            Show(new[] { "left" }, null, "left");
            Assert.AreEqual("left", _cables.PlugPath);
            Assert.IsFalse(_cables.AimsAtPlug(new Ray(Vector3.zero, new Vector3(-1f, 0f, 4f).normalized), 0.02f, out _));
            // Above it and to the right.
            Vector3 plug = new Vector3(-1f, 0.5f, 4f) + Vector3.up * (EditOverlay.HandleSizeAt(Mathf.Sqrt(17f)) * 5f)
                + new Vector3(4f, 0f, 1f).normalized * (EditOverlay.HandleSizeAt(Mathf.Sqrt(17f)) * 7f);
            Assert.IsTrue(_cables.AimsAtPlug(new Ray(Vector3.zero, plug.normalized), 0.02f, out float distance));
            Assert.AreEqual(plug.magnitude, distance, 0.01f);

            Show(new[] { "left" });
            Assert.IsFalse(_cables.AimsAtPlug(new Ray(Vector3.zero, plug.normalized), 0.02f, out _));
        }
    }
}
