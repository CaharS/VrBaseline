using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;

namespace VrBaseline.Tests.Authoring
{
    public class PrecisePlacementTests
    {
        static readonly Pose s_Turned = new Pose(new Vector3(1.03f, 0.33f, 2.01f), Quaternion.Euler(10f, 40f, 0f));
        static readonly Bounds s_Box = new Bounds(new Vector3(0f, 0.1f, 0f), new Vector3(0.4f, 0.6f, 0.2f));

        [Test]
        public void AnArrowMovesOnOneAxisAndNeverTurns()
        {
            for (int axis = 0; axis < MoveArrows.Count; axis++)
            {
                var move = new ObjectMove(s_Turned, s_Box, axis);
                move.Pull(0.52f, 0.05f);

                Assert.AreEqual(s_Turned.rotation, move.Pose.rotation);
                Assert.AreEqual(1f, move.Factor);
                Vector3 moved = move.Pose.position - s_Turned.position;
                Assert.AreEqual(0.52f, moved[axis], 0.03f);
                moved[axis] = 0f;
                Assert.AreEqual(Vector3.zero, moved);
            }
        }

        [Test]
        public void AnArrowEndsOnTheLinesOfTheGrid()
        {
            var sideways = new ObjectMove(s_Turned, s_Box, 0);
            sideways.Pull(-0.4f, 0.25f);
            Assert.AreEqual(0.75f, sideways.Pose.position.x, 1e-4f);

            // Heights are those of the lowest point.
            var up = new ObjectMove(s_Turned, s_Box, 1);
            up.Pull(0.4f, 0.25f);
            Assert.AreEqual(0.5f, up.Pose.position.y + EditSnap.Lowest(s_Box, s_Turned.rotation), 1e-4f);
        }

        [Test]
        public void AnArrowBarelyPulledMovesNothing()
        {
            var move = new ObjectMove(s_Turned, s_Box, 2);

            move.Pull(0.02f, 0.05f);
            Assert.AreEqual(s_Turned.position, move.Pose.position);
            move.Pull(0.013f, 0f);
            Assert.AreEqual(2.023f, move.Pose.position.z, 1e-4f);
        }

        [Test]
        public void StepsAreChosenOneByOne()
        {
            Assert.AreEqual(0.05f, EditSnap.StepFor(1f));
            Assert.AreEqual(0.25f, EditSnap.StepFor(10f));
            Assert.AreEqual(0.1f, EditSnap.NextStep(0.05f, 1));
            Assert.AreEqual(0.02f, EditSnap.NextStep(0.05f, -1));
            Assert.AreEqual(0.01f, EditSnap.NextStep(0.01f, -1));
            Assert.AreEqual(2.5f, EditSnap.NextStep(2.5f, 1));
        }

        [Test]
        public void TheNextLineIsNeverSkipped()
        {
            Assert.AreEqual(3.4f, EditSnap.NextLine(3.375f, 0.05f, 1), 1e-4f);
            Assert.AreEqual(3.35f, EditSnap.NextLine(3.375f, 0.05f, -1), 1e-4f);
            Assert.AreEqual(3.45f, EditSnap.NextLine(3.4f, 0.05f, 1), 1e-4f);
            Assert.AreEqual(-0.05f, EditSnap.NextLine(0f, 0.05f, -1), 1e-4f);
        }

        [Test]
        public void TipsStayClearOfTheCubes()
        {
            const float size = 0.015f;
            float length = MoveArrows.LengthAt(1.5f, 1f);

            // Inside, outside and beside the end of an arrow.
            Assert.AreEqual(length, MoveArrows.Past(new Vector3(0.05f, 0f, 0f), length, size));
            Assert.AreEqual(length, MoveArrows.Past(new Vector3(0.6f, 0f, 0f), length, size));
            Assert.AreEqual(length, MoveArrows.Past(new Vector3(length, 0.1f, 0f), length, size));
            for (float at = 0.05f; at < 0.6f; at += 0.01f)
            {
                float longer = MoveArrows.Past(new Vector3(0f, 0f, at), length, size);
                Vector3 tip = MoveArrows.Tip(Vector3.zero, 2, longer, size);
                Assert.Greater(Mathf.Abs(tip.z - at), size * 3f, $"Cube at {at}.");
            }
        }

        [Test]
        public void AnArrowIsHeldByItsOuterPart()
        {
            Assert.Less(MoveArrows.MissShaft(RayTo(new Vector3(0.8f, 0f, 0f)), Vector3.zero, 0, 1f, out float distance), 1e-3f);
            Assert.AreEqual(Mathf.Sqrt(1f + 0.64f), distance, 1e-3f);
            Assert.AreEqual(float.MaxValue, MoveArrows.MissShaft(RayTo(Vector3.zero), Vector3.zero, 0, 1f, out _));
            Assert.AreEqual(float.MaxValue, MoveArrows.MissShaft(new Ray(Vector3.back, Vector3.back), Vector3.zero, 0, 1f, out _));
            // Pointing almost at the eye, the middle of the object is still its own.
            Assert.AreEqual(float.MaxValue, MoveArrows.MissShaft(new Ray(new Vector3(-0.3f, 0f, -1f), new Vector3(0.3f, 0f, 1f).normalized), Vector3.zero, 2, 1f, out _));
        }

        [Test]
        public void AHandHoldsTheThickPartOfAnArrow()
        {
            Assert.AreEqual(0.02f, MoveArrows.FromShaft(new Vector3(0.5f, 0.02f, 0f), Vector3.zero, 0, 1f), 1e-4f);
            Assert.AreEqual(0.1f, MoveArrows.FromShaft(new Vector3(1.1f, 0f, 0f), Vector3.zero, 0, 1f), 1e-4f);
            // The zero point is the object's own.
            Assert.AreEqual(float.MaxValue, MoveArrows.FromShaft(new Vector3(0.1f, 0f, 0f), Vector3.zero, 0, 1f));
        }

        [Test]
        public void TheUprightGridStandsBehindTheWidestSide()
        {
            var wall = new Vector3(2f, 1f, 0.05f);
            Assert.AreEqual(Vector3.forward, EditGrid.SideBehind(new Vector3(0.5f, 0f, 1f), wall));
            Assert.AreEqual(Vector3.back, EditGrid.SideBehind(new Vector3(1f, 0f, -1f), wall));
            // From its end the wide side would only be a line.
            Assert.AreEqual(Vector3.right, EditGrid.SideBehind(new Vector3(1f, 0f, 0.001f), wall));

            Vector3 turned = EditGrid.HalfSize(wall, Quaternion.Euler(0f, 90f, 0f));
            Assert.Less(Vector3.Distance(new Vector3(0.05f, 1f, 2f), turned), 1e-4f);
        }

        static Ray RayTo(Vector3 point) => new Ray(Vector3.back, point - Vector3.back);

        [Test]
        public void TheGridNeverBecomesAHaze()
        {
            Assert.AreEqual(0.05f, EditGrid.CellFor(0.05f, 1.5f, 0.2f), 1e-5f);
            Assert.AreEqual(0.05f, EditGrid.CellFor(0.01f, 1.5f, 0.2f), 1e-5f);
            Assert.AreEqual(0.25f, EditGrid.CellFor(0.05f, 12f, 0.2f), 1e-5f);
            Assert.GreaterOrEqual(EditGrid.CellFor(0.05f, 3f, 5f), 0.5f);
        }
    }
}
