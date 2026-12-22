using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Authoring
{
    public class EditDragTests
    {
        static readonly Bounds s_Crate = new Bounds(Vector3.zero, Vector3.one * 0.5f);
        static readonly Pose s_Start = new Pose(new Vector3(1.03f, 0.25f, 2f), Quaternion.identity);

        [Test]
        public void ShakyHandsNeitherTiltNorLift()
        {
            var drag = new ObjectDrag(s_Start, s_Crate, Hand(0f, 1f, 0f));
            drag.Follow(new Pose(new Vector3(0.31f, 1.01f, 0f), Quaternion.Euler(1f, 1f, 3f)), 0f, 0f, 1f);

            Pose shown = drag.Snapped(0.05f, 0.5f, out float factor);

            Assert.AreEqual(1f, factor);
            Assert.AreEqual(Quaternion.identity, shown.rotation);
            Assert.AreEqual(0.25f, shown.position.y, 1e-4f);
            Assert.AreEqual(0f, Mathf.Repeat(shown.position.x + 0.001f, 0.05f), 0.002f, "Not on the grid.");
        }

        [Test]
        public void TurnedObjectsStandOnTheFloor()
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(0.2f, 2f, 0.2f));
            var drag = new ObjectDrag(new Pose(Vector3.up, Quaternion.identity), bounds, Hand(0f, 1f, 0f));
            drag.Follow(new Pose(new Vector3(0f, 0.12f, 0f), Quaternion.Euler(0f, 0f, 87f)), 0f, 0f, 1f);

            Pose shown = drag.Snapped(0.05f, 2f, out _);

            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, shown.rotation), 0.1f);
            Assert.AreEqual(0f, shown.position.y - 0.1f, 1e-3f);
        }

        [Test]
        public void FreeDraggingFollowsTheHandExactly()
        {
            var drag = new ObjectDrag(s_Start, s_Crate, Hand(0f, 0f, 0f));
            drag.Follow(new Pose(Vector3.zero, Quaternion.Euler(0f, 90f, 0f)), 0f, 0f, 1f);

            Pose shown = drag.Snapped(0f, 0.5f, out _);

            Assert.Less(Vector3.Distance(new Vector3(2f, 0.25f, -1.03f), shown.position), 1e-3f);
        }

        [Test]
        public void ReachStopsBeforeTheHand()
        {
            var drag = new ObjectDrag(new Pose(Vector3.forward * 2f, Quaternion.identity), s_Crate, Hand(0f, 0f, 0f));
            drag.Follow(Hand(0f, 0f, 0f), 1f, 0f, 1f);
            Assert.AreEqual(3f, drag.Exact.position.z, 1e-4f);
            drag.Follow(Hand(0f, 0f, 0f), -10f, 0f, 1f);
            Assert.AreEqual(0.1f, drag.Exact.position.z, 1e-4f);
        }

        [Test]
        public void TwoHandsTurnAndResizeAroundTheirMiddle()
        {
            var drag = new ObjectDrag(new Pose(Vector3.zero, Quaternion.identity), s_Crate, Hand(-0.2f, 0f, 0f));
            drag.StartBoth(Hand(-0.2f, 0f, 0f), new Vector3(0.2f, 0f, 0f), 1f);
            drag.FollowBoth(Hand(0f, 0f, 0.4f), new Vector3(0f, 0f, -0.4f), 1f, 100f);

            Assert.AreEqual(2f, drag.Factor, 1e-4f);
            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, drag.Exact.rotation), 0.1f);
            Assert.Less(Vector3.Distance(Vector3.up * 0.25f, drag.Exact.position), 1e-3f, "Its underside must stay where it was.");

            drag.FollowBoth(Hand(0f, 0f, 40f), new Vector3(0f, 0f, -40f), 1f, 100f);
            Assert.AreEqual(100f, drag.Factor, 1e-2f, "Things must not grow without end.");
        }

        [Test]
        public void SmallResizesDoNotCount()
        {
            Assert.AreEqual(1f, EditSnap.Factor(1.04f, 0.5f, 0.05f));
            Assert.AreEqual(1.2f, EditSnap.Factor(1.22f, 0.5f, 0.05f), 1e-4f);
            Assert.AreEqual(1.04f, EditSnap.Factor(1.04f, 0.5f, 0f));
        }

        [Test]
        public void PullingOneSideLeavesTheOther()
        {
            var data = new ObjectData { shape = ObjectShape.Cube, size = new Vector3(0.3f, 0.05f, 4f) };
            var start = new Pose(new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 90f, 0f));
            var stretch = new ObjectStretch(start, new Bounds(Vector3.zero, data.size), data, 5);
            Assert.Less(Vector3.Distance(new Vector3(2f, 1f, 0f), stretch.Origin), 1e-4f);

            stretch.Pull(1.02f, 0.05f);

            Assert.AreEqual(5f, stretch.Size.z, 1e-4f);
            Assert.AreEqual(0.3f, stretch.Size.x);
            Assert.Less(Vector3.Distance(new Vector3(0.5f, 1f, 0f), stretch.Pose.position), 1e-4f);
        }

        [Test]
        public void ObjectsOfPartsGrowAsAWhole()
        {
            var data = new ObjectData();
            data.children.Add("a", new ObjectData());
            var bounds = new Bounds(Vector3.up, Vector3.one * 2f);
            var stretch = new ObjectStretch(new Pose(Vector3.zero, Quaternion.identity), bounds, data, 3);

            stretch.Pull(2f, 0f);

            Assert.IsFalse(stretch.IsSingle);
            Assert.AreEqual(2f, stretch.Factor, 1e-4f);
            Assert.AreEqual(0f, stretch.Pose.position.y, 1e-4f, "It stands on the floor and must go on doing so.");
        }

        [Test]
        public void BeamFindsThePlaceOnTheLine()
        {
            var ray = new Ray(new Vector3(3f, 0f, -5f), Vector3.forward);
            Assert.IsTrue(ObjectStretch.TryAlongLine(Vector3.zero, Vector3.right, ray, out float distance));
            Assert.AreEqual(3f, distance, 1e-4f);
            Assert.IsFalse(ObjectStretch.TryAlongLine(Vector3.zero, Vector3.forward, ray, out _));
        }

        static Pose Hand(float x, float y, float z) => new Pose(new Vector3(x, y, z), Quaternion.identity);
    }
}
