using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class SceneryMergerTests
    {
        GameObject _root;
        readonly Dictionary<string, ExperienceObject> _built = new Dictionary<string, ExperienceObject>();

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root");
            _root.transform.position = new Vector3(3f, 0f, 0f);
            _built.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (MeshRenderer merged in Merged())
                Object.DestroyImmediate(merged.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(_root);
        }

        void BuildAndMerge(string objects)
        {
            var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
            var resolver = new TemplateResolver(new Dictionary<string, JObject>());
            var builder = new ObjectBuilder(resolver, palette, _root.transform);
            foreach (JProperty entry in JObject.Parse(objects).Properties())
                _built.Add(entry.Name, builder.Build(entry.Name, resolver.Resolve((JObject)entry.Value)));
            new SceneryMerger().Merge(_built.Values, _root.transform);
        }

        MeshRenderer[] Merged() =>
            _root.GetComponentsInChildren<MeshRenderer>(true).Where(renderer => renderer.name == "Scenery").ToArray();

        MeshRenderer ShapeOf(string id) => _built[id].transform.Find(ObjectBuilder.ShapeName).GetComponent<MeshRenderer>();

        [Test]
        public void StillObjectsOfOneColourBecomeOneMeshInTheSamePlace()
        {
            BuildAndMerge(@"{ 'a': { 'shape': 'Cube', 'position': [1, 0, 1] }, 'b': { 'shape': 'Cube', 'position': [3, 0, 1], 'size': [1, 2, 1] } }");

            Bounds expected = ShapeOf("a").bounds;
            expected.Encapsulate(ShapeOf("b").bounds);
            MeshRenderer merged = Merged().Single();
            Assert.Less(Vector3.Distance(expected.center, merged.bounds.center), 0.001f);
            Assert.Less(Vector3.Distance(expected.size, merged.bounds.size), 0.001f);
            Assert.IsFalse(ShapeOf("a").enabled);
            Assert.IsNotNull(ShapeOf("a").GetComponent<Collider>());
        }

        [Test]
        public void ObjectsWithBehavioursKeepTheirOwnRenderer()
        {
            BuildAndMerge(@"{
                'a': { 'shape': 'Cube' }, 'b': { 'shape': 'Cube' },
                'c': { 'shape': 'Cube', 'behaviours': { 'physical': {} } },
                'd': { 'shape': 'Cube', 'children': { 'lid': { 'shape': 'Cube', 'behaviours': { 'mechanism': {} } } } } }");

            Assert.AreEqual(1, Merged().Length);
            Assert.IsTrue(ShapeOf("c").enabled);
            Assert.IsTrue(ShapeOf("d").enabled);
        }

        [Test]
        public void TextDoesNotKeepItsBoardFromMerging()
        {
            BuildAndMerge(@"{ 'a': { 'shape': 'Cube' }, 'b': { 'shape': 'Cube', 'children': { 'words': { 'behaviours': { 'text': {} } } } } }");

            Assert.AreEqual(1, Merged().Length);
            Assert.IsFalse(ShapeOf("b").enabled);
            Assert.IsTrue(_built["b"].transform.Find("words/Text").GetComponent<MeshRenderer>().enabled);
        }

        [Test]
        public void ClimbableObjectsMergeButStayClimbable()
        {
            BuildAndMerge(@"{ 'a': { 'shape': 'Cube' }, 'b': { 'shape': 'Cube', 'behaviours': { 'climbable': {} } } }");

            Assert.AreEqual(1, Merged().Length);
            Assert.IsFalse(ShapeOf("b").enabled);
            CollectionAssert.Contains(_built["b"].GetComponent<VrBaseline.Behaviours.Objects.Climbable>().colliders, ShapeOf("b").GetComponent<Collider>());
        }

        [Test]
        public void PartsOfWhatMovesAsAWholeAreDrawnTogetherAndMoveWithIt()
        {
            BuildAndMerge(@"{ 'crane': { 'position': [0, 5, 0], 'behaviours': { 'mover': {} }, 'children': {
                'a': { 'shape': 'Cube' }, 'b': { 'shape': 'Cube', 'position': [2, 0, 0] },
                'cap': { 'shape': 'Cube', 'behaviours': { 'pressable': {} } } } } }");

            MeshRenderer merged = Merged().Single();
            Assert.AreSame(_built["crane"].transform, merged.transform.parent);
            Assert.Less(Vector3.Distance(new Vector3(4f, 5f, 0f), merged.bounds.center), 0.001f);
            Assert.IsTrue(_built["crane"].transform.Find("cap/" + ObjectBuilder.ShapeName).GetComponent<MeshRenderer>().enabled);
        }

        [Test]
        public void PartsThatABehaviourMovesByNameStaySeparate()
        {
            BuildAndMerge(@"{ 'winch': { 'behaviours': { 'winch': {}, 'mover': {} }, 'children': { 'a': { 'shape': 'Cube' }, 'b': { 'shape': 'Cube' } } } }");

            Assert.IsEmpty(Merged());
        }

        [Test]
        public void DifferentColoursAndFarApartObjectsStaySeparate()
        {
            BuildAndMerge(@"{ 'a': { 'shape': 'Cube' }, 'b': { 'shape': 'Cube', 'color': '#FF0000' }, 'c': { 'shape': 'Cube', 'position': [100, 0, 0] } }");

            Assert.IsEmpty(Merged());
            Assert.IsTrue(ShapeOf("a").enabled);
        }
    }
}
