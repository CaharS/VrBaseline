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
                body.Move(head, turn, left ?? LeftDown, Quaternion.identity, right ?? RightDown, Quaternion.identity, Frame);
        }

        // Head and hands keep their places to each other while the chair under them turns, a little shaky as always.
        // Returns how far the body lagged behind at most.
        static float Swivel(BodyEstimate body, Quaternion look, Vector3 left, Vector3 right, float speed, float seconds)
        {
            var shake = new System.Random(3);
            float Shake() => ((float)shake.NextDouble() - 0.5f) * 0.001f;
            Vector3 eyes = EyesOn(new Vector3(0f, 1.26f, 0f), look);
            Hold(body, eyes, look, 0.5f, left, right);
            float worst = 0f;
            float start = Yaw(body);
            for (float t = 0f; t < seconds; t += Frame)
            {
                Quaternion chair = Quaternion.Euler(0f, speed * t, 0f);
                body.Move(chair * eyes, chair * look, chair * left + new Vector3(Shake(), Shake(), Shake()), chair, chair * right + new Vector3(Shake(), Shake(), Shake()), chair, Frame);
                worst = Mathf.Max(worst, Mathf.Abs(Mathf.DeltaAngle(start + speed * t, Yaw(body))));
            }
            return worst;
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
        public void OnAStepTheWholeBodyIsHigherAndOtherwiseTheSame()
        {
            BodyEstimate onFloor = Standing();
            BodyEstimate onStep = Standing();
            onStep.Floor = 0.2f;
            var up = new Vector3(0f, 0.2f, 0f);
            Hold(onFloor, new Vector3(0f, 1.3f, 0f), Quaternion.identity, 2f);
            Hold(onStep, new Vector3(0f, 1.5f, 0f), Quaternion.identity, 2f, LeftDown + up, RightDown + up);
            Assert.AreEqual(onFloor.StandingEyes, onStep.StandingEyes, 0.001f, "nobody grows on a step");
            Assert.Less(Vector3.Distance(onFloor.Waist + up, onStep.Waist), 0.001f);
            Assert.Less(Vector3.Distance(onFloor.Shoulders + up, onStep.Shoulders), 0.001f);
            Assert.AreEqual(0.2f, onStep.Foot(1f).y, 0.001f);
        }

        [Test]
        public void TheBodyFollowsTheHeadOnlyBeyondAGlance()
        {
            BodyEstimate body = Standing();
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 14f, 0f), 2f);
            Assert.AreEqual(0f, Yaw(body), 0.5f);
            // Nobody turns the head this far: the hands hang still by accident.
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 90f, 0f), 2f);
            Assert.That(Yaw(body), Is.InRange(50f, 76f));
        }

        [TestCase(0f, 60f)]
        [TestCase(0f, 150f)]
        [TestCase(60f, 90f)]
        [TestCase(30f, -120f)]
        public void OnASwivelChairTheBodyTurnsAlong(float pitch, float speed)
        {
            Quaternion look = Quaternion.Euler(pitch, 0f, 0f);
            Assert.Less(Swivel(Standing(), look, new Vector3(-0.2f, 1.05f, 0.35f), new Vector3(0.2f, 1.1f, 0.35f), speed, 1.5f), Mathf.Abs(speed) * 0.1f, "hands in front");
            Assert.Less(Swivel(Standing(), look, LeftDown, RightDown, speed, 1.5f), Mathf.Abs(speed) * 0.1f, "hands down");
            Assert.Less(Swivel(Standing(), look, LeftDown, new Vector3(0.15f, 1.35f, 0.6f), speed, 1.5f), Mathf.Abs(speed) * 0.1f, "aiming with one hand");
        }

        [Test]
        public void HeadOrHandsAloneDoNotTurnTheBodyAtOnce()
        {
            BodyEstimate body = Standing();
            for (float t = 0f; t < 0.3f; t += Frame)
            {
                Quaternion turn = Quaternion.Euler(0f, 100f * t, 0f);
                body.Move(new Vector3(0f, 1.6f, 0f), Quaternion.identity, turn * LeftDown, turn, turn * RightDown, turn, Frame);
            }
            Assert.AreEqual(0f, Yaw(body), 6f, "hands");
            body = Standing();
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 30f, 0f), 0.1f);
            Assert.AreEqual(0f, Yaw(body), 5f, "head");
        }

        [Test]
        public void HangingHandsHoldTheBodyWhileTheHeadLooksAside()
        {
            BodyEstimate body = Standing();
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 50f, 0f), 3f);
            Assert.Less(Yaw(body), 25f);
        }

        [Test]
        public void HandsHeldInFrontKeepTheChestWhileTheHeadLooksAround()
        {
            BodyEstimate body = Standing();
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, 60f, 0f), 2f, new Vector3(-0.15f, 1.25f, 0.4f), new Vector3(0.15f, 1.25f, 0.4f));
            Assert.Less(Yaw(body), 35f);
        }

        // Only the head turns, the hands still hang where they were.
        static void Go(BodyEstimate body, float look, Vector3 ride, float seconds)
        {
            Quaternion turn = Quaternion.Euler(0f, look, 0f);
            for (float t = 0f; t < seconds; t += Frame)
                body.Move(EyesOn(new Vector3(0f, 1.38f, 0f), turn), turn, LeftDown, Quaternion.identity, RightDown, Quaternion.identity, Frame, ride);
        }

        [TestCase(50f, 1f)]
        [TestCase(-70f, 1f)]
        [TestCase(50f, -1f)]
        public void WalkingWhereTheHeadLooksTurnsTheBodyThereSoon(float look, float forwards)
        {
            BodyEstimate body = Standing();
            Go(body, look, Vector3.zero, 1f);
            Assert.Greater(Mathf.Abs(look - Yaw(body)), 20f, "standing");
            Go(body, look, Quaternion.Euler(0f, look, 0f) * new Vector3(0f, 0f, forwards * 2f), 0.4f);
            Assert.AreEqual(look, Yaw(body), 12f, "walking");
        }

        [Test]
        public void SidestepsDoNotTurnTheBody()
        {
            BodyEstimate body = Standing();
            Go(body, 0f, new Vector3(2f, 0f, 0f), 2f);
            Assert.AreEqual(0f, Yaw(body), 1f);
        }

        [Test]
        public void StepsWithinTheRoomTurnTheBodyToo()
        {
            BodyEstimate body = Standing();
            Quaternion turn = Quaternion.Euler(0f, 50f, 0f);
            Vector3 way = turn * Vector3.forward * 0.9f;
            for (float t = 0f; t < 1f; t += Frame)
                body.Move(EyesOn(new Vector3(0f, 1.38f, 0f) + way * t, turn), turn, LeftDown + way * t, Quaternion.identity, RightDown + way * t, Quaternion.identity, Frame);
            Assert.AreEqual(50f, Yaw(body), 15f);
        }

        static BodyEstimate Seated(float yaw = 0f)
        {
            var body = new BodyEstimate { Seat = new Pose(new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, yaw, 0f)) };
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.identity, 0.5f);
            return body;
        }

        [Test]
        public void OnASeatTheHipsStayAndTheBackLeansToTheHead()
        {
            BodyEstimate body = Seated();
            Vector3 waist = body.Waist;
            Assert.Less(Vector3.Distance(waist, body.SeatWaist), 0.01f);
            Assert.Less(Quaternion.Angle(body.ChestTurn, Quaternion.identity), 3f);
            foreach (Vector3 lean in new[] { new Vector3(0.2f, -0.04f, 0f), new Vector3(0f, -0.06f, 0.25f), new Vector3(-0.1f, 0f, -0.05f) })
            {
                Hold(body, new Vector3(0f, 1.6f, 0f) + lean, Quaternion.identity, 1f);
                Assert.Less(Vector3.Distance(waist, body.Waist), 0.02f, "lean " + lean);
                Assert.Less(Vector3.Distance(waist + lean, body.Shoulders - new Vector3(0f, BodyEstimate.WaistToShoulders, 0f)), 0.06f, "lean " + lean);
                Assert.AreEqual(Quaternion.identity, body.WaistTurn);
            }
        }

        // Pulled to a handle, or standing up in the room.
        [TestCase(0f, 0f, 0.45f)]
        [TestCase(0f, 0.4f, 0f)]
        [TestCase(0.1f, 0.3f, 0.2f)]
        [TestCase(0f, -0.3f, 0f)]
        public void OnASeatTheHipsComeAlongWhenTheBackDoesNotReach(float x, float y, float z)
        {
            BodyEstimate body = Seated();
            var moved = new Vector3(x, y, z);
            Vector3 last = body.Waist;
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                body.Move(new Vector3(0f, 1.6f, 0f) + moved * t, Quaternion.identity, LeftDown, Quaternion.identity, RightDown, Quaternion.identity, Frame);
                Assert.Less(Vector3.Distance(last, body.Waist), 0.03f, "jumps at " + t);
                last = body.Waist;
                Assert.AreEqual(BodyEstimate.WaistToShoulders * body.Size, Vector3.Distance(body.Waist, body.Shoulders), 0.001f);
                Assert.Less(Vector3.Distance(body.Neck, body.Shoulders), 0.17f);
            }
        }

        [TestCase(0f)]
        [TestCase(90f)]
        public void OnASeatOnlyTheChestTurnsAndNotAllTheWay(float yaw)
        {
            BodyEstimate body = Seated(yaw);
            foreach (float look in new[] { 40f, 80f, 170f })
            {
                Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.Euler(0f, yaw + look, 0f), 3f, Quaternion.Euler(0f, yaw + look, 0f) * LeftDown, Quaternion.Euler(0f, yaw + look, 0f) * RightDown);
                Assert.AreEqual(0f, Quaternion.Angle(Quaternion.Euler(0f, yaw, 0f), body.HipFacing), 0.1f);
                Assert.AreEqual(0f, Quaternion.Angle(Quaternion.Euler(0f, yaw, 0f), body.WaistTurn), 0.1f);
                Assert.AreEqual(Mathf.Min(look, 65f), Mathf.DeltaAngle(yaw, body.Facing.eulerAngles.y), 16f, "look " + look);
            }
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
        public void SittingStraightensTheBackAndStandingUpEndsIt()
        {
            BodyEstimate body = Standing();
            Hold(body, new Vector3(0f, 1.18f, 0f), Quaternion.identity, 0.3f);
            Assert.Greater(Quaternion.Angle(body.ChestTurn, body.Facing), 15f, "on the way down it bends");
            Hold(body, new Vector3(0f, 1.18f, 0f), Quaternion.identity, 15f);
            Assert.Less(Quaternion.Angle(body.ChestTurn, body.Facing), 2f);
            Assert.AreEqual(1.6f, body.StandingEyes, 0.01f);
            Hold(body, new Vector3(0f, 1.6f, 0f), Quaternion.identity, 0.1f);
            Hold(body, new Vector3(0f, 1.18f, 0f), Quaternion.identity, 0.3f);
            Assert.Greater(Quaternion.Angle(body.ChestTurn, body.Facing), 15f, "bends again after standing up");
        }

        [Test]
        public void TheHipsStayBackHoweverLongThePlayerBendsDown()
        {
            BodyEstimate body = Standing();
            Quaternion down = Quaternion.Euler(60f, 0f, 0f);
            Vector3 bent = EyesOn(new Vector3(0f, 0.95f, 0.3f), down);
            Hold(body, bent, down, 0.3f);
            Vector3 waist = body.Waist;
            Assert.Less(waist.z, body.Neck.z - 0.25f);
            Hold(body, bent, down, 15f);
            Assert.Less(Vector3.Distance(waist, body.Waist), 0.03f);
            // The belt tilts with the chest, never more than it.
            float belt = Quaternion.Angle(body.WaistTurn, body.Facing);
            Assert.That(belt, Is.InRange(10f, Quaternion.Angle(body.ChestTurn, body.Facing)));
        }

        [Test]
        public void WhoeverStartsOnAChairIsNotShort()
        {
            BodyEstimate body = Standing(1.18f);
            Assert.AreEqual(BodyEstimate.UsualEyes, body.StandingEyes);
            Hold(body, new Vector3(0f, 1.7f, 0f), Quaternion.identity, 20f);
            Assert.AreEqual(1.7f, body.StandingEyes, 0.01f);
        }

        [Test]
        public void AMeasuredSizeStaysAsItIs()
        {
            BodyEstimate body = Standing();
            body.SetSize(1.72f, 0.6f);
            Hold(body, new Vector3(0f, 1.8f, 0f), Quaternion.identity, 20f);
            Assert.AreEqual(1.72f, body.StandingEyes);
            Assert.AreEqual(0.6f, body.ArmLength);
            body.ForgetSize();
            Hold(body, new Vector3(0f, 1.8f, 0f), Quaternion.identity, 0.1f);
            Assert.AreEqual(1.8f, body.StandingEyes, 0.001f);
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
