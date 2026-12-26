using NUnit.Framework;
using UnityEngine;
using VrBaseline.Admin;
using VrBaseline.Core;

namespace VrBaseline.Tests.Admin
{
    public class MonitorTests
    {
        GameObject _root;
        MonitorView _view;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Monitor Test");
            _view = new MonitorView(_root.transform, _root.AddComponent<Camera>());
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        static Ray Through(Vector3 from, Vector3 to) => new Ray(from, (to - from).normalized);

        [Test]
        public void DraggedThingSlidesOverTheGround()
        {
            var eye = new Vector3(0f, 2f, -3f);
            var held = new Vector3(0f, 0.5f, 1f);
            var carry = new MouseCarry();
            carry.Begin(Through(eye, held), Vector3.Distance(eye, held));
            carry.Move(Through(eye, new Vector3(1.5f, 0.5f, 2f)), false, 0f);
            Assert.That(Vector3.Distance(carry.Point, new Vector3(1.5f, 0.5f, 2f)), Is.LessThan(0.001f));
        }

        [Test]
        public void LiftedThingOnlyGoesUpAndDown()
        {
            var eye = new Vector3(0f, 1f, -3f);
            var held = new Vector3(0f, 0.5f, 1f);
            var carry = new MouseCarry();
            carry.Begin(Through(eye, held), Vector3.Distance(eye, held));
            carry.Move(Through(eye, held), true, 0f);
            carry.Move(Through(eye, new Vector3(0.7f, 1.4f, 1f)), true, 0f);
            Assert.That(Vector3.Distance(carry.Point, new Vector3(0f, 1.4f, 1f)), Is.LessThan(0.001f));

            Vector3 lifted = carry.Point;
            carry.Move(Through(eye, new Vector3(0.7f, 1.4f, 1f)), false, 0f);
            Assert.That(Vector3.Distance(carry.Point, lifted), Is.LessThan(0.3f), "It must not jump when Shift is let go.");
        }

        [Test]
        public void HorizonDoesNotCarryThingsAway()
        {
            var eye = new Vector3(0f, 1.6f, 0f);
            var held = new Vector3(0f, 0.5f, 3f);
            var carry = new MouseCarry();
            carry.Begin(Through(eye, held), Vector3.Distance(eye, held));
            carry.Move(new Ray(eye, new Vector3(0f, -0.001f, 1f).normalized), false, 0f);
            carry.Move(new Ray(eye, new Vector3(0f, 0.3f, 1f).normalized), false, 0f);
            Assert.AreEqual(held.z, carry.Point.z, 0.001f);
        }

        [Test]
        public void WheelTurnsAddUp()
        {
            var carry = new MouseCarry();
            var ray = new Ray(new Vector3(0f, 2f, 0f), new Vector3(0f, -1f, 1f).normalized);
            carry.Begin(ray, 2f);
            carry.Move(ray, false, 15f);
            carry.Move(ray, false, 15f);
            Assert.AreEqual(30f, carry.Turn);
        }

        [Test]
        public void OrbitingKeepsWhatIsLookedAt()
        {
            _view.Stand(new Vector3(1f, 2f, -4f), 20f, 15f, 3f);
            Vector3 place = _view.Place;
            _view.Orbit(new Vector2(200f, -80f));
            Assert.That(Vector3.Distance(place, _view.Place), Is.LessThan(0.001f));
            Assert.AreEqual(3f, Vector3.Distance(place, _view.Eye.position), 0.001f);
        }

        [Test]
        public void ZoomingInNeverReachesThePlace()
        {
            _view.Stand(Vector3.zero, 0f, 0f, 2f);
            _view.Zoom(3f);
            float near = _view.Eye.position.z;
            Assert.That(near, Is.GreaterThan(0.5f).And.LessThan(2f));
            _view.Zoom(-3f);
            Assert.AreEqual(0f, _view.Eye.position.z, 0.001f);
        }

        [Test]
        public void LooksAtAllOfAThing()
        {
            _view.Stand(new Vector3(5f, 5f, 5f), 200f, 30f, 2f);
            _view.LookAt(new Vector3(1f, 0f, 1f), 4f);
            Assert.That(Vector3.Distance(_view.Place, new Vector3(1f, 0f, 1f)), Is.LessThan(0.001f));
            Assert.Greater(Vector3.Distance(_view.Eye.position, new Vector3(1f, 0f, 1f)), 4f);
        }

        [Test]
        public void PlaceBeforeAWallIsOnTheGround()
        {
            GameObject floor = Box(new Vector3(500f, -0.5f, 500f), new Vector3(10f, 1f, 10f));
            GameObject wall = Box(new Vector3(500f, 1.5f, 503f), new Vector3(10f, 3f, 0.2f));
            Physics.SyncTransforms();
            _view.Stand(new Vector3(500f, 1.6f, 500f), 0f, 0f, 2f);
            Assert.IsTrue(_view.TryFindPlace(out Vector3 place));
            Assert.AreEqual(0f, place.y, 0.001f);
            Assert.That(place.z, Is.GreaterThan(502f).And.LessThan(502.9f));
            Object.DestroyImmediate(floor);
            Object.DestroyImmediate(wall);
        }

        static GameObject Box(Vector3 at, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = at;
            box.transform.localScale = size;
            return box;
        }

        [Test]
        public void PanelInAPlaceOnTheScreenNeedsNoCanvas()
        {
            var place = new GameObject("Place", typeof(RectTransform));
            place.transform.SetParent(_root.transform, false);
            RectTransform content = PanelUi.CreateCanvas(place.transform, new Vector2(300f, 200f), 1f, null);
            Assert.AreSame(place.transform, content.parent);
            Assert.AreEqual(Vector3.one, content.localScale);
            Assert.AreEqual(new Vector2(300f, 200f), content.sizeDelta);
            Assert.IsNull(place.GetComponentInChildren<Canvas>());
        }
    }
}
