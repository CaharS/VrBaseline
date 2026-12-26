using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Authoring
{
    public class EditSelectionTests
    {
        readonly Dictionary<string, ExperienceObject> _objects = new Dictionary<string, ExperienceObject>();
        EditSelection _selection;

        [SetUp]
        public void SetUp()
        {
            _selection = new EditSelection();
            Place("a", new Vector3(1f, 0.5f, 0f));
            Place("b", new Vector3(3f, 0.5f, 0f));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ExperienceObject placed in _objects.Values)
                Object.DestroyImmediate(placed.gameObject);
            _objects.Clear();
        }

        ExperienceObject Place(string id, Vector3 position)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = position;
            var placed = cube.AddComponent<ExperienceObject>();
            placed.Initialize(id, new ObjectData());
            _objects[id] = placed;
            return placed;
        }

        void SelectBoth()
        {
            _selection.Set(_objects["a"]);
            _selection.Add(_objects["b"]);
        }

        static void AreClose(Vector3 expected, Vector3 actual) => Assert.Less(Vector3.Distance(expected, actual), 1e-4f, $"{expected} but was {actual}");

        [Test]
        public void OneObjectIsMeasuredAlongItsOwnAxes()
        {
            _objects["a"].transform.rotation = Quaternion.Euler(0f, 45f, 0f);

            _selection.Set(_objects["a"]);

            AreClose(Vector3.one, _selection.Bounds.size);
            Assert.AreEqual(45f, _selection.Pose.rotation.eulerAngles.y, 0.01f);
            Assert.AreEqual(_objects["a"], _selection.Single);
        }

        [Test]
        public void SeveralShareOneBox()
        {
            SelectBoth();

            AreClose(new Vector3(3f, 1f, 1f), _selection.Bounds.size);
            AreClose(new Vector3(2f, 0.5f, 0f), _selection.ToWorld.MultiplyPoint3x4(_selection.Bounds.center));
            Assert.IsNull(_selection.Single);
        }

        [Test]
        public void TheyMoveTurnAndGrowTogether()
        {
            SelectBoth();

            _selection.Show(new Pose(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 90f, 0f)), 2f);

            AreClose(new Vector3(0f, 1f, 0f), _objects["a"].transform.position);
            AreClose(new Vector3(0f, 1f, -4f), _objects["b"].transform.position);
            AreClose(Vector3.one * 2f, _objects["b"].transform.localScale);
            Assert.AreEqual(90f, _objects["b"].transform.eulerAngles.y, 0.01f);
        }

        [Test]
        public void TurnedGroupKeepsItsTightBoxWhenRebuilt()
        {
            SelectBoth();
            Quaternion turn = Quaternion.Euler(0f, 45f, 0f);
            _selection.Show(new Pose(_selection.Pose.position, turn), 1f);
            foreach (string id in _objects.Keys.ToArray())
            {
                ExperienceObject old = _objects[id];
                Place(id, old.transform.position).transform.rotation = old.transform.rotation;
                Object.DestroyImmediate(old.gameObject);
            }

            Assert.IsTrue(_selection.Refresh(id => _objects.TryGetValue(id, out ExperienceObject found) ? found : null));

            AreClose(new Vector3(3f, 1f, 1f), _selection.Bounds.size);
            _selection.Straighten();
            Assert.Greater(_selection.Bounds.size.z, 2f);
        }

        [Test]
        public void DeletedObjectsLeaveTheSelection()
        {
            SelectBoth();
            Object.DestroyImmediate(_objects["a"].gameObject);
            _objects.Remove("a");

            _selection.Refresh(id => _objects.TryGetValue(id, out ExperienceObject found) ? found : null);

            CollectionAssert.AreEqual(new[] { "b" }, _selection.Ids);
            AreClose(new Vector3(3f, 0.5f, 0f), _selection.Pose.position);
        }
    }
}
