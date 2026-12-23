using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class ClimbingFeetTests
    {
        const float Frame = 1f / 72f;

        // On a wall right before the player. A hand that holds stays where it is in the world.
        class Climber
        {
            public readonly BodyEstimate Body = new BodyEstimate();
            public readonly ClimbingFeet Feet = new ClimbingFeet();
            public Vector3 Rig;
            public Vector3 Left = new Vector3(-0.2f, 1.45f, 0.4f);
            public Vector3 Right = new Vector3(0.2f, 1.45f, 0.4f);
            public bool LeftHolds = true;
            public bool RightHolds = true;

            public Climber()
            {
                Step();
                Feet.Begin(Rig + LegPose.HipOf(Body, -1f) + new Vector3(0f, -0.6f, 0.2f), Rig + LegPose.HipOf(Body, 1f) + new Vector3(0f, -0.6f, 0.2f));
                Wait(1f);
            }

            public void Step()
            {
                Body.Move(new Vector3(0f, 1.6f, 0f), Quaternion.identity, Left - Rig, Quaternion.identity, Right - Rig, Quaternion.identity, Frame);
                Feet.Move(Body, new Pose(Rig, Quaternion.identity), new ClimbingHands { Left = Left - Rig, Right = Right - Rig, LeftHolds = LeftHolds, RightHolds = RightHolds }, Frame);
            }

            public void Wait(float seconds)
            {
                for (float t = 0f; t < seconds; t += Frame)
                    Step();
            }

            public void Pull(Vector3 way, float seconds)
            {
                for (float t = 0f; t < seconds; t += Frame)
                {
                    Rig += way * (Frame / seconds);
                    Step();
                }
            }

            public void Reach(bool right, Vector3 way, float seconds)
            {
                if (right) RightHolds = false; else LeftHolds = false;
                for (float t = 0f; t < seconds; t += Frame)
                {
                    if (right) Right += way * (Frame / seconds); else Left += way * (Frame / seconds);
                    Step();
                }
                LeftHolds = RightHolds = true;
            }

            // At the end of the leg when it does not reach, as it is drawn.
            public Vector3 Foot(float side)
            {
                Vector3 hip = Rig + LegPose.HipOf(Body, side);
                return hip + Vector3.ClampMagnitude(Feet.Ankle(side) - hip, LegPose.Length);
            }

            public float Below(float side) => Rig.y + LegPose.HipOf(Body, side).y - Foot(side).y;
        }

        [Test]
        public void FeetStandStillWhileBothHandsPull()
        {
            var climber = new Climber();
            Vector3 left = climber.Foot(-1f), right = climber.Foot(1f);
            climber.Pull(new Vector3(0f, 0.12f, 0f), 0.4f);
            Assert.Less(Vector3.Distance(left, climber.Foot(-1f)), 0.001f);
            Assert.Less(Vector3.Distance(right, climber.Foot(1f)), 0.001f);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AHandReachingUpLiftsTheFootOnTheOtherSide(bool right)
        {
            var climber = new Climber();
            float other = right ? -1f : 1f;
            Vector3 lifted = climber.Foot(other), stands = climber.Foot(-other);
            climber.Reach(right, new Vector3(0f, 0.45f, 0f), 0.5f);
            Assert.Greater(climber.Foot(other).y, lifted.y + 0.12f);
            Assert.AreEqual(stands.y, climber.Foot(-other).y, 0.001f);
        }

        [Test]
        public void AHandReachingAsideTakesTheFootBelowItAlong()
        {
            var climber = new Climber();
            Vector3 left = climber.Foot(-1f), right = climber.Foot(1f);
            climber.Reach(true, new Vector3(0.4f, 0f, 0f), 0.5f);
            Assert.Greater(climber.Foot(1f).x, right.x + 0.12f);
            Assert.AreEqual(left.x, climber.Foot(-1f).x, 0.01f);
        }

        // Up and down a ladder, hand over hand: the feet never move the same way together, keep up with the body, and
        // do not jump.
        [TestCase(1f)]
        [TestCase(-1f)]
        public void ClimbingALadderTheFeetTakeTurns(float up)
        {
            var climber = new Climber();
            var last = new[] { climber.Foot(-1f), climber.Foot(1f) };
            float together = 0f, time = 0f, back = 0f;
            void Look()
            {
                float a = climber.Foot(-1f).y - last[0].y, b = climber.Foot(1f).y - last[1].y;
                time += Frame;
                if (a * b > 0f && Mathf.Min(Mathf.Abs(a), Mathf.Abs(b)) > 0.2f * Frame)
                    together += Frame;
                back += Mathf.Max(0f, -a * up) + Mathf.Max(0f, -b * up);
                Assert.Less(Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)), 0.06f);
                last[0] = climber.Foot(-1f);
                last[1] = climber.Foot(1f);
            }
            for (int rung = 0; rung < 8; rung++)
            {
                bool right = rung % 2 == 0;
                if (right) climber.RightHolds = false; else climber.LeftHolds = false;
                for (float t = 0f; t < 0.4f; t += Frame)
                {
                    // Every hand goes past the other one.
                    Vector3 way = new Vector3(0f, (rung == 0 ? 0.3f : 0.6f) * up * Frame / 0.4f, 0f);
                    if (right) climber.Right += way; else climber.Left += way;
                    climber.Step();
                    Look();
                }
                climber.LeftHolds = climber.RightHolds = true;
                for (float t = 0f; t < 0.5f; t += Frame)
                {
                    climber.Rig += new Vector3(0f, 0.3f * up * Frame / 0.5f, 0f);
                    climber.Step();
                    Look();
                }
                for (float side = -1f; side < 2f; side += 2f)
                    Assert.That(climber.Below(side), Is.InRange(0.1f, 0.8f), "rung " + rung);
            }
            Assert.Less(together / time, 0.1f, "both feet moved together");
            Assert.Less(back, 0.25f, "feet went the wrong way");
        }
    }
}
