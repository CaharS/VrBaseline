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
        public void ArmsSweptBackDiveAheadAndArmsReachingAheadPushBack()
        {
            Vector3 swept = Direction(new Vector3(-0.45f, 1.15f, -0.42f), new Vector3(0.45f, 1.15f, -0.42f));
            Assert.Less(Vector3.Angle(Vector3.forward, swept), 5f);
            Assert.Greater(swept.magnitude, 0.9f);

            Vector3 reaching = Direction(new Vector3(-0.2f, 1.35f, 0.6f), new Vector3(0.2f, 1.35f, 0.6f));
            Assert.Less(Vector3.Angle(Vector3.back, reaching), 5f);
            Assert.That(reaching.magnitude, Is.InRange(0.4f, swept.magnitude - 0.1f), "back is slower");
        }

        [Test]
        public void ThePlayerSlipsToTheSideOfTheLowerHand()
        {
            Vector3 right = Direction(new Vector3(-0.65f, 1.6f, -0.05f), new Vector3(0.65f, 1.1f, -0.05f));
            Assert.Less(Vector3.Angle(Vector3.right, right), 10f);
            Assert.Greater(right.magnitude, 0.6f);
            Vector3 left = Direction(new Vector3(-0.65f, 1.1f, -0.05f), new Vector3(0.65f, 1.6f, -0.05f));
            Assert.Less((left + right).magnitude, 0.01f);
        }

        [Test]
        public void LyingDownDoesNotChangeWhereTheArmsSteer()
        {
            var hands = (new Vector3(-0.5f, 1.3f, -0.2f), new Vector3(0.6f, 1.1f, -0.25f));
            BodyEstimate body = Body();
            Vector3 upright = FallSteering.Direction(body, hands.Item1, hands.Item2);
            body.Lying = 1f;
            body.Move(new Vector3(0f, 1.6f, 0f), Quaternion.identity, new Vector3(-0.25f, 0.75f, 0.1f), Quaternion.identity, new Vector3(0.25f, 0.75f, 0.1f), Quaternion.identity, 0f);
            Assert.Less((FallSteering.Direction(body, hands.Item1, hands.Item2) - upright).magnitude, 1e-3f);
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
