using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class LegPoseTests
    {
        static BodyEstimate BodyAt(float eyes, float look = 0f, float ahead = 0f)
        {
            var body = new BodyEstimate();
            Quaternion straight = Quaternion.identity;
            void Hold(Vector3 head, Quaternion turn)
            {
                for (int i = 0; i < 60; i++)
                    body.Move(head, turn, new Vector3(-0.25f, 0.7f, 0.1f), straight, new Vector3(0.25f, 0.7f, 0.1f), straight, 1f / 72f);
            }
            Hold(new Vector3(0f, 1.6f, 0f), straight);
            Hold(new Vector3(0f, eyes, ahead), Quaternion.Euler(look, 0f, 0f));
            return body;
        }

        static readonly Vector3 LeftAnkle = new Vector3(-0.1f, LegPose.AnkleHeight, -0.06f);

        [Test]
        public void StandingTheLegIsNearlyStraightAndTheFootFlat()
        {
            LegPose leg = LegPose.Solve(BodyAt(1.6f), -1f, LeftAnkle, Quaternion.identity);
            Assert.Greater(Vector3.Distance(leg.Hip, leg.Ankle), LegPose.Length * 0.96f);
            Assert.Less(Quaternion.Angle(leg.FootTurn, Quaternion.identity), 10f);
            Assert.Greater(leg.Knee.z, (leg.Hip.z + leg.Ankle.z) * 0.5f);
        }

        // Like a skydiver: the trunk goes back from the head, the knees hang below it and the feet are up.
        [Test]
        public void LyingOnTheAirTheKneesAreLowAndTheFeetUp()
        {
            BodyEstimate body = BodyAt(1.6f);
            body.Lying = 1f;
            body.Move(new Vector3(0f, 1.6f, 0f), Quaternion.identity, new Vector3(-0.6f, 1.4f, 0f), Quaternion.identity, new Vector3(0.6f, 1.4f, 0f), Quaternion.identity, 0f);
            Assert.Less(body.Waist.z, body.Neck.z - 0.4f);
            Assert.AreEqual(body.Shoulders.y, body.Waist.y, 0.12f);

            var feet = new Footwork((Vector3 at, out float height) => { height = 0f; return false; });
            feet.Move(body, new Pose(Vector3.zero, Quaternion.identity), LegSupport.Nothing, 0f, 1f / 72f);
            for (int side = -1; side < 2; side += 2)
            {
                Pose ankle = feet.Ankle(side);
                LegPose leg = LegPose.Solve(body, side, ankle.position, ankle.rotation);
                Assert.Less(leg.Knee.y, leg.Hip.y);
                Assert.Greater(leg.Ankle.y, leg.Hip.y + 0.1f);
                Assert.Less(leg.Ankle.z, leg.Hip.z - 0.5f);
                Assert.Less((leg.FootTurn * Vector3.forward).z, -0.8f, "pointed toes");
            }
        }

        // However low the player goes, bone lengths stay and the knee points ahead and above the floor.
        [Test]
        public void CrouchingBendsTheKneeForwards()
        {
            for (float eyes = 1.5f; eyes > 0.55f; eyes -= 0.1f)
            {
                LegPose leg = LegPose.Solve(BodyAt(eyes, 20f, 0.1f), -1f, LeftAnkle, Quaternion.identity);
                Assert.AreEqual(LegPose.Thigh, Vector3.Distance(leg.Hip, leg.Knee), 0.002f, "thigh at " + eyes);
                Assert.AreEqual(LegPose.Shin, Vector3.Distance(leg.Knee, leg.Ankle), 0.002f, "shin at " + eyes);
                Assert.Greater(leg.Knee.z, leg.Hip.z);
                Assert.Greater(leg.Knee.y, 0.1f);
                Assert.Less(leg.Knee.x, 0f);
            }
        }

        // The foot was left behind or the player stretches: it stands on its toes, and the leg keeps its length.
        [Test]
        public void AFootOutOfReachStandsOnItsToes()
        {
            var behind = new Vector3(-0.1f, LegPose.AnkleHeight, -0.45f);
            LegPose leg = LegPose.Solve(BodyAt(1.6f), -1f, behind, Quaternion.identity);
            Assert.LessOrEqual(Vector3.Distance(leg.Hip, leg.Ankle), LegPose.Length);
            Assert.Greater(leg.Ankle.y, behind.y + 0.03f);
            Vector3 toe = leg.Ankle + leg.FootTurn * new Vector3(0f, -LegPose.AnkleHeight, 0.12f);
            Assert.AreEqual(0f, toe.y, 0.05f);
        }

        [Test]
        public void AFootFarAheadStandsOnItsHeel()
        {
            var ahead = new Vector3(-0.1f, LegPose.AnkleHeight, 0.25f);
            LegPose leg = LegPose.Solve(BodyAt(1.6f), -1f, ahead, Quaternion.identity);
            Assert.LessOrEqual(Vector3.Distance(leg.Hip, leg.Ankle), LegPose.Length);
            Vector3 heel = leg.Ankle + leg.FootTurn * new Vector3(0f, -LegPose.AnkleHeight, -0.06f);
            Vector3 toe = leg.Ankle + leg.FootTurn * new Vector3(0f, -LegPose.AnkleHeight, 0.12f);
            Assert.AreEqual(0f, heel.y, 0.05f);
            Assert.Greater(toe.y, heel.y + 0.03f);
        }

        [Test]
        public void ASeatedLegHasItsKneeAtTheHeightOfTheHip()
        {
            BodyEstimate body = BodyAt(1.6f);
            Vector3 hip = LegPose.HipOf(body, 1f);
            LegPose leg = LegPose.Solve(body, 1f, hip + new Vector3(0.02f, -LegPose.Shin, 0.4f), Quaternion.identity);
            Assert.AreEqual(hip.y, leg.Knee.y, 0.05f);
            Assert.AreEqual(hip.z + 0.4f, leg.Knee.z, 0.05f);
        }
    }
}
