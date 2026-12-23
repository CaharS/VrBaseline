using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class GloveShapeTests
    {
        static BodyPoints Glove(BodyPart hand, float side)
        {
            var points = new BodyPoints();
            GloveShape.Add(points, hand, side);
            return points;
        }

        [Test]
        public void TheLeftGloveIsTheRightOneInAMirror()
        {
            BodyPoints left = Glove(BodyPart.LeftHand, -1f);
            BodyPoints right = Glove(BodyPart.RightHand, 1f);
            Assert.AreEqual(right.Count, left.Count);
            for (int i = 0; i < right.Count; i++)
                Assert.Less(Vector3.Distance(Vector3.Scale(right.Positions[i], new Vector3(-1f, 1f, 1f)), left.Positions[i]), 1e-5f);

            Vector3 point = right.Positions[right.Count - 1];
            Vector3 opened = GloveShape.Fingers(1f, 0f).MultiplyPoint3x4(point);
            point.x = -point.x;
            opened.x = -opened.x;
            Assert.Less(Vector3.Distance(opened, GloveShape.Fingers(-1f, 0f).MultiplyPoint3x4(point)), 1e-5f);
        }

        [Test]
        public void EveryPartOfTheHandHasPointsThatAreBuiltFromTheOutside()
        {
            BodyPoints points = Glove(BodyPart.RightHand, 1f);
            CollectionAssert.AreEquivalent(new[] { BodyPart.RightHand, BodyPart.RightIndex, BodyPart.RightFingers },
                points.Parts.Select(p => (BodyPart)(int)p.x).Distinct());
            for (int i = 0; i < points.Count; i++)
                Assert.AreEqual(1f, points.Normals[i].magnitude, 0.001f);
        }

        // Closed they lie against the handle and the trigger, open they stand off from them.
        [TestCase(-1f)]
        [TestCase(1f)]
        public void LettingGoTakesTheFingersOffTheController(float side)
        {
            var hand = side < 0f ? BodyPart.LeftHand : BodyPart.RightHand;
            BodyPoints points = Glove(hand, side);
            Assert.AreEqual(Matrix4x4.identity, GloveShape.Index(side, 1f));
            Assert.AreEqual(Matrix4x4.identity, GloveShape.Fingers(side, 1f));

            Quaternion toController = BodyMesh.HandTurn;
            Vector3 Middle(int part, Matrix4x4 bend)
            {
                var of = Enumerable.Range(0, points.Count).Where(i => (int)points.Parts[i].x == part).ToArray();
                Vector3 sum = Vector3.zero;
                foreach (int i in of)
                    sum += bend.MultiplyPoint3x4(points.Positions[i]);
                return toController * (sum / of.Length) + ArmPose.HandToWrist;
            }

            Vector3 fingers = Middle((int)hand + 2, GloveShape.Fingers(side, 0f)) - Middle((int)hand + 2, Matrix4x4.identity);
            Assert.Less(fingers.y, -0.003f, "fingers go down");

            Vector3 tip = Enumerable.Range(0, points.Count).Where(i => (int)points.Parts[i].x == (int)hand + 1)
                .Select(i => points.Positions[i]).OrderByDescending(p => (toController * p).z).First();
            Vector3 index = toController * (GloveShape.Index(side, 0f).MultiplyPoint3x4(tip) - tip);
            Assert.Greater(index.z, 0.003f, "the fingertip goes ahead");
            Assert.Less(Mathf.Abs(index.x), 0.006f, "and stays before the trigger");
        }
    }
}
