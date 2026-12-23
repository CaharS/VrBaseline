using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class FallSteeringTests
    {
        static BodyEstimate Body()
        {
            var body = new BodyEstimate();
            body.Move(new Vector3(0f, 1.6f, 0f), Quaternion.identity, new Vector3(-0.25f, 0.75f, 0.1f), Quaternion.identity, new Vector3(0.25f, 0.75f, 0.1f), Quaternion.identity, 0.01f);
            return body;
        }

        static Vector3 Direction(Vector3 left, Vector3 right) => FallSteering.Direction(Body(), left, right);

        [Test]
        public void HangingArmsAndArmsHeldOutToBothSidesDoNotSteer()
        {
            Assert.AreEqual(Vector3.zero, Direction(new Vector3(-0.25f, 0.75f, 0.1f), new Vector3(0.25f, 0.75f, 0.1f)));
            Assert.AreEqual(Vector3.zero, Direction(new Vector3(-0.2f, 0.95f, 0.35f), new Vector3(0.2f, 0.95f, 0.35f)), "at rest before the belly");
            Assert.AreEqual(Vector3.zero, Direction(new Vector3(-0.85f, 1.35f, -0.08f), new Vector3(0.85f, 1.38f, -0.06f)));
        }

        [Test]
        public void BothArmsForwardSteerForwardAndOneArmAsideSteersLess()
        {
            Vector3 ahead = Direction(new Vector3(-0.2f, 1.35f, 0.6f), new Vector3(0.2f, 1.35f, 0.6f));
            Assert.Less(Vector3.Angle(Vector3.forward, ahead), 5f);
            Assert.Greater(ahead.magnitude, 0.95f);
            Vector3 aside = Direction(new Vector3(-0.25f, 0.75f, 0.1f), new Vector3(0.85f, 1.35f, 0f));
            Assert.Less(Vector3.Angle(Vector3.right, aside), 15f);
            Assert.That(aside.magnitude, Is.InRange(0.3f, 0.8f));
        }

        [Test]
        public void SlowFallsDoNotDriftAndFastOnesHaveALimit()
        {
            Vector3 drift = Vector3.zero;
            for (int i = 0; i < 300; i++)
                drift = FallSteering.Drift(drift, Vector3.right, 3.9f, 0.01f);
            Assert.AreEqual(Vector3.zero, drift);
            for (int i = 0; i < 600; i++)
                drift = FallSteering.Drift(drift, Vector3.right, 90f, 0.01f);
            Assert.AreEqual(12f, drift.x, 0.1f);
            for (int i = 0; i < 300; i++)
                drift = FallSteering.Drift(drift, Vector3.zero, 90f, 0.01f);
            Assert.Less(drift.magnitude, 0.2f);
        }
    }
}
