using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class BodyMeasuresTests
    {
        static readonly Vector3 Neck = new Vector3(0f, 1.48f, 0f);

        static bool Read(Vector3 left, Vector3 right, out float span) => ArmsOut.TryRead(Neck, Vector3.forward, left, right, out span);

        [Test]
        public void ArmsHeldOutAreRecognised()
        {
            Assert.IsTrue(Read(new Vector3(-0.7f, 1.4f, 0f), new Vector3(0.7f, 1.35f, 0.05f), out float span));
            Assert.AreEqual(1.4f, span, 0.01f);
            Assert.IsTrue(Read(new Vector3(-0.68f, 1.3f, 0.12f), new Vector3(0.68f, 1.45f, 0.12f), out _), "a little sloppy");
        }

        [Test]
        public void OtherPosesAreNot()
        {
            Assert.IsFalse(Read(new Vector3(-0.25f, 0.8f, 0f), new Vector3(0.25f, 0.8f, 0f), out _), "hanging");
            Assert.IsFalse(Read(new Vector3(-0.2f, 1.4f, 0.6f), new Vector3(0.2f, 1.4f, 0.6f), out _), "ahead");
            Assert.IsFalse(Read(new Vector3(-0.7f, 1.4f, 0f), new Vector3(0.3f, 1.4f, 0.1f), out _), "one arm bent");
            Assert.IsFalse(Read(new Vector3(-0.5f, 1.9f, 0f), new Vector3(0.5f, 1.9f, 0f), out _), "up");
            Assert.IsFalse(Read(new Vector3(0.7f, 1.4f, 0f), new Vector3(-0.7f, 1.4f, 0f), out _), "crossed");
            Assert.IsFalse(ArmsOut.TryRead(Neck, new Vector3(0f, -0.8f, 0.6f), new Vector3(-0.7f, 1.4f, 0f), new Vector3(0.7f, 1.4f, 0f), out _), "looking down");
        }

        [TestCase(1.6f, 1.39f, 171, 52)]
        [TestCase(1.75f, 1.6f, 187, 61)]
        [TestCase(1.2f, 1.02f, 128, 38)]
        public void HeightAndArmsComeFromThePose(float eyes, float span, int height, int arm)
        {
            BodyMeasures measures = BodyMeasures.FromPose(eyes, span);
            Assert.IsFalse(measures.automatic);
            Assert.AreEqual(height, measures.height);
            Assert.AreEqual(arm, measures.arm, 1);
            Assert.AreEqual(eyes, measures.Eyes, 0.006f);
        }

        [Test]
        public void SittingPlayersAreMeasuredByTheirArms()
        {
            BodyMeasures measures = BodyMeasures.FromPose(1.18f, 1.39f);
            Assert.AreEqual(171, measures.height, 1);
            Assert.AreEqual(52, measures.arm, 1);
        }
    }
}
