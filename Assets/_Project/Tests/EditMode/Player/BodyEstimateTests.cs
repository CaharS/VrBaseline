using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class BodyEstimateTests
    {
        const float Frame = 1f / 72f;
        static readonly Vector3 LeftDown = new Vector3(-0.25f, 0.75f, 0.1f);
        static readonly Vector3 RightDown = new Vector3(0.25f, 0.75f, 0.1f);

        // Nods and looks around like a person does: the neck on the shoulders bends a little, the head on it the rest.
        static Vector3 EyesOn(Vector3 neckBase, Quaternion turn)
        {
            Vector3 angles = turn.eulerAngles;
            Vector3 top = neckBase + Quaternion.Euler(Mathf.DeltaAngle(0f, angles.x) * 0.4f, 0f, 0f) * new Vector3(0f, 0.1f, 0f);
            return top + turn * new Vector3(0f, 0.12f, 0.09f);
        }

        static void Hold(BodyEstimate body, Vector3 head, Quaternion turn, float seconds, Vector3? left = null, Vector3? right = null)
        {
            for (float t = 0f; t < seconds; t += Frame)
                body.Move(head, turn, left ?? LeftDown, right ?? RightDown, Frame);
        }

        static BodyEstimate Standing(float eyes = 1.6f)
        {
            var body = new BodyEstimate();
            Hold(body, new Vector3(0f, eyes, 0f), Quaternion.identity, 0.1f);
            return body;
        }

        static float Yaw(BodyEstimate body) => Mathf.DeltaAngle(0f, body.Facing.eulerAngles.y);

        [TestCase(1.4f)]
        [TestCase(1.6f)]
        [TestCase(1.85f)]
        public void WaistIsAtTheUsualHeightWhenStanding(float eyes) =>
            Assert.AreEqual(eyes * 0.57f, Standing(eyes).Waist.y, 0.03f);

        [Test]
        public void NoddingLeavesTheBodyWhereItIs()
        {
            BodyEstimate body = Standing();
            Vector3 waist = body.Waist;
            Vector3 neckBase = body.Neck - new Vector3(0f, 0.1f, 0f);
            foreach (float pitch in new[] { 30f, 60f, 85f, -40f })
            {
                Quaternion turn = Quaternion.Euler(pitch, 0f, 0f);
                Hold(body, EyesOn(neckBase, turn), turn, 1f);
                Assert.Less(Vector3.Distance(waist, body.Waist), 0.02f, "pitch " + pitch);
                Assert.AreEqual(0f, Yaw(body), 1f);
            }
        }

        [Test]
        public void CrouchingLowersAndTiltsTheTrunkWithoutSquashingIt()
        {
            BodyEstimate body = Standing();
            float length = Vector3.Distance(body.Shoulders, body.Waist);
            float last = body.Waist.y;
            for (float eyes = 1.5f; eyes > 0.4f; eyes -= 0.1f)
            {
                Hold(body, new Vector3(0f, eyes, 0f), Quaternion.identity, 0.1f);
                Assert.AreEqual(length, Vector3.Distance(body.Shoulders, body.Waist), 0.02f);
                Assert.LessOrEqual(body.Waist.y, last + 0.001f);
                last = body.Waist.y;
                if (eyes > 0.5f)
                    Assert.GreaterOrEqual(body.Waist.y, 0.34f);
            }
            Assert.Less(body.Waist.z, -0.2f);
        }

        [Test]
        public void TheBodyFollowsTheHeadOnlyBeyondAGlance()
        {
            BodyEstimate body = Standing();
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 14f, 0f), 2f);
            Assert.AreEqual(0f, Yaw(body), 0.5f);
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 90f, 0f), 2f);
            Assert.AreEqual(75f, Yaw(body), 2f);
        }

        [Test]
        public void HandsHeldInFrontKeepTheChestWhileTheHeadLooksAround()
        {
            BodyEstimate body = Standing();
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 60f, 0f), 2f, new Vector3(-0.15f, 1.25f, 0.4f), new Vector3(0.15f, 1.25f, 0.4f));
            Assert.Less(Yaw(body), 35f);
        }

        [Test]
        public void ReachingForTheHipDoesNotTurnItAway()
        {
            BodyEstimate body = Standing();
            Quaternion down = Quaternion.Euler(50f, 45f, 0f);
            Hold(body, EyesOn(body.Neck - new Vector3(0f, 0.1f, 0f), down), down, 2f, null, new Vector3(0.3f, 0.95f, 0f));
            Assert.AreEqual(0f, Yaw(body), 0.5f);
        }

        [Test]
        public void AHeadsetLiftedOverTheHeadIsForgotten()
        {
            BodyEstimate body = Standing();
            Hold(body, new Vector3(0f, 1.9f, 0f), Quaternion.identity, 1.5f);
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.identity, 40f);
            Assert.AreEqual(1.6f, body.StandingEyes, 0.03f);
            Hold(body, new Vector3(0f, 0.9f, 0f), Quaternion.identity, 120f);
            Assert.AreEqual(1.6f, body.StandingEyes, 0.03f, "crouching is not being short");
        }

        [Test]
        public void ReadingTheFloorForAWhileIsNotBeingShort()
        {
            BodyEstimate body = Standing();
            Quaternion down = Quaternion.Euler(70f, 0f, 0f);
            Hold(body, EyesOn(body.Neck - new Vector3(0f, 0.1f, 0f), down), down, 60f);
            Assert.AreEqual(1.6f, body.StandingEyes, 0.03f);
        }

        [Test]
        public void AnUntrackedHeadsetOnTheFloorSaysNothing()
        {
            var body = new BodyEstimate();
            Hold(body, Vector3.zero, Quaternion.identity, 1f);
            Assert.AreEqual(BodyEstimate.UsualEyes, body.StandingEyes);
            Hold(body, new Vector3(0f, 1.75f, 0f), Quaternion.identity, 0.05f);
            Assert.AreEqual(1.75f, body.StandingEyes, 0.001f);
        }
    }
}
