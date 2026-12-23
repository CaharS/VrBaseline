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
            var drag = new ObjectDrag(s_Start, s_Crate, Hand(0f, 1f, 0f), 1f);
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
            var drag = new ObjectDrag(new Pose(Vector3.up, Quaternion.identity), bounds, Hand(0f, 1f, 0f), 1f);
            drag.Follow(new Pose(new Vector3(0f, 0.12f, 0f), Quaternion.Euler(0f, 0f, 87f)), 0f, 0f, 1f);

            Pose shown = drag.Snapped(0.05f, 2f, out _);

            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, shown.rotation), 0.1f);
            Assert.AreEqual(0f, shown.position.y - 0.1f, 1e-3f);
        }

        [Test]
        public void FreeDraggingFollowsTheHandExactly()
        {
            var drag = new ObjectDrag(s_Start, s_Crate, Hand(0f, 0f, 0f), 1.75f);
            drag.Follow(new Pose(Vector3.zero, Quaternion.Euler(0f, 90f, 0f)), 0f, 0f, 1f);

            Pose shown = drag.Snapped(0f, 0.5f, out _);

            Assert.Less(Vector3.Distance(new Vector3(2f, 0.25f, -1.03f), shown.position), 1e-3f);
        }

        [Test]
        public void ReachStopsBeforeTheHand()
        {
            var drag = new ObjectDrag(new Pose(Vector3.forward * 2f, Quaternion.identity), s_Crate, Hand(0f, 0f, 0f), 1.75f);
            drag.Follow(Hand(0f, 0f, 0f), 1f, 0f, 1f);
            Assert.AreEqual(3f, drag.Exact.position.z, 1e-4f);
            drag.Follow(Hand(0f, 0f, 0f), -10f, 0f, 1f);
            Assert.AreEqual(0.1f, drag.Exact.position.z, 1e-4f);
        }

        [Test]
        public void GroupsAreResizedAsAWhole()
        {
            var bounds = new Bounds(new Vector3(1f, 0f, 0f), new Vector3(3f, 1f, 1f));
            var stretch = new ObjectStretch(s_Start, bounds, null, 1);

            stretch.Pull(1.5f, 0f);

            Assert.IsFalse(stretch.IsSingle);
            Assert.AreEqual(1.5f, stretch.Factor, 1e-4f);
            Vector3 fixedSide = s_Start.position + ObjectStretch.HandlePosition(bounds, 0);
            Assert.Less(Vector3.Distance(fixedSide, stretch.Pose.position + ObjectStretch.HandlePosition(bounds, 0) * stretch.Factor), 1e-4f);
        }

        // Touched off centre, or held by two beams from three metres away.
        [TestCase(0f, 0f)]
        [TestCase(3f, 2.5f)]
        [TestCase(0f, 1.2f)]
        public void BothHandsKeepThePointsTheyHold(float ahead, float otherAhead)
        {
            Pose left = new Pose(new Vector3(-0.2f, 1f, 0f), Quaternion.Euler(0f, 5f, 0f));
            Pose right = new Pose(new Vector3(0.3f, 1.2f, 0.1f), Quaternion.Euler(3f, -4f, 0f));
            var start = new Pose(new Vector3(0.4f, 1.1f, ahead), Quaternion.Euler(0f, 30f, 0f));
            var drag = new ObjectDrag(start, s_Crate, left, ahead);
            drag.StartBoth(left, right, otherAhead, 0f, 0.5f);
            Vector3 onObject = InObject(drag, Held(left, ahead));
            Vector3 otherOnObject = InObject(drag, Held(right, otherAhead));

            for (int i = 0; i < 10; i++)
            {
                left = new Pose(left.position + new Vector3(-0.02f, 0.01f, 0.01f), left.rotation * Quaternion.Euler(0f, -0.5f, 0f));
                right = new Pose(right.position + new Vector3(0.03f, 0.02f, -0.01f), right.rotation * Quaternion.Euler(0.4f, 0.5f, 0f));
                drag.FollowBoth(left, right, 1f, 100f);
            }

            Assert.Greater(drag.Factor, 1.05f);
            Assert.Less(Vector3.Distance(Held(left, ahead), OnObject(drag, onObject)), 2e-3f);
            Assert.Less(Vector3.Distance(Held(right, otherAhead), OnObject(drag, otherOnObject)), 2e-3f);
        }

        [Test]
        public void LettingGoLandsWhereTheBoxWasShown()
        {
            var drag = new ObjectDrag(s_Start, s_Crate, Hand(0.78f, 0.25f, 2f), 0f);
            drag.StartBoth(Hand(0.78f, 0.25f, 2f), Hand(1.28f, 0.25f, 2f), 0f, 0.05f, 0.5f);
            drag.FollowBoth(Hand(0.78f, 0.25f, 2f), Hand(1.36f, 0.27f, 2f), 1f, 100f);
            Assert.AreEqual(0.78f, drag.Exact.position.x - drag.Factor * 0.25f, 2e-3f, "The hand that did not move must keep its side.");
            Pose box = drag.Snapped(0.05f, 0.5f, out float boxFactor);

            drag.EndBoth(Hand(0.78f, 0.25f, 2f), false, 0.05f, 0.5f);

            Pose shown = drag.Snapped(0.05f, 0.5f, out float factor);
            Assert.AreEqual(1.2f, factor, 1e-3f);
            Assert.AreEqual(boxFactor, factor, 1e-4f);
            Assert.AreEqual(s_Start.rotation, shown.rotation);
            Assert.Less(Vector3.Distance(box.position, shown.position), 1e-4f);
        }

        [Test]
        public void ThingsDoNotGrowWithoutEnd()
        {
            var drag = new ObjectDrag(new Pose(Vector3.zero, Quaternion.identity), s_Crate, Hand(-0.2f, 0f, 0f), 0f);
            drag.StartBoth(Hand(-0.2f, 0f, 0f), Hand(0.2f, 0f, 0f), 0f, 0f, 0.5f);
            drag.FollowBoth(Hand(0f, 0f, 40f), Hand(0f, 0f, -40f), 1f, 100f);
            Assert.AreEqual(100f, drag.Factor, 1e-2f);
            Assert.AreEqual(90f, Quaternion.Angle(Quaternion.identity, drag.Exact.rotation), 0.1f);
        }

        [Test]
        public void PointsOnTopOfEachOtherOnlyMoveIt()
        {
            var drag = new ObjectDrag(new Pose(Vector3.forward * 3f, Quaternion.identity), s_Crate, Hand(-0.2f, 0f, 0f), 3f);
            Pose other = new Pose(new Vector3(0.2f, 0f, 0f), Quaternion.LookRotation(new Vector3(-0.39f, 0f, 3f)));
            drag.StartBoth(Hand(-0.2f, 0f, 0f), other, 3f, 0f, 0.5f);
            drag.FollowBoth(Hand(-0.2f, 0.02f, 0f), other, 1f, 100f);
            Assert.AreEqual(1f, drag.Factor, 1e-4f);
            Assert.AreEqual(Quaternion.identity, drag.Exact.rotation);
        }

        [Test]
        public void SnappingTwiceIsSnappingOnce()
        {
            for (int i = 0; i < 200; i++)
            {
                float factor = EditSnap.Factor(0.7f + i * 0.004f, 1.01f, 0.05f);
                Assert.AreEqual(factor, EditSnap.Factor(factor, 1.01f, 0.05f), 1e-4f);

                Quaternion start = Quaternion.Euler(0f, 7f, 0f);
                Quaternion turned = EditSnap.Rotation(start, Quaternion.Euler(0f, i * 0.5f, 0f));
                Assert.Less(Quaternion.Angle(turned, EditSnap.Rotation(start, turned)), 0.1f);

                Vector3 moved = EditSnap.Position(s_Start.position, 0f, s_Start.position + Vector3.one * i * 0.003f, 0f, 0.05f, 2f);
                Assert.Less(Vector3.Distance(moved, EditSnap.Position(s_Start.position, 0f, moved, 0f, 0.05f, 2f)), 1e-4f);
            }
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

        static Vector3 Held(Pose hand, float ahead) => hand.position + hand.rotation * Vector3.forward * ahead;

        static Vector3 InObject(ObjectDrag drag, Vector3 point) =>
            Quaternion.Inverse(drag.Exact.rotation) * (point - drag.Exact.position) / drag.Factor;

        static Vector3 OnObject(ObjectDrag drag, Vector3 point) => drag.Exact.position + drag.Exact.rotation * point * drag.Factor;

        static Pose Hand(float x, float y, float z) => new Pose(new Vector3(x, y, z), Quaternion.identity);
    }
}
