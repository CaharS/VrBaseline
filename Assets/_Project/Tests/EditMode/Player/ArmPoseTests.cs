using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class ArmPoseTests
    {
        static readonly Vector3 Head = new Vector3(0f, 1.6f, 0f);
        // The controller is held with the ray about in line with the forearm.
        static readonly Quaternion HandInForearm = Quaternion.Inverse(Quaternion.LookRotation(new Vector3(0f, 0.2f, 0.98f), Vector3.up));

        static BodyEstimate Standing()
        {
            var body = new BodyEstimate();
            At(body, Head);
            return body;
        }

        static void At(BodyEstimate body, Vector3 head) => body.Move(head, Quaternion.identity, new Vector3(-0.2f, 0.8f, 0.1f), Quaternion.identity,
            new Vector3(0.2f, 0.8f, 0.1f), Quaternion.identity, false, 0.01f);

        // Right arm: x outwards, y up, z ahead.
        static (Vector3 elbow, Vector3 hand, Quaternion turn) Real(BodyEstimate body, Vector3 upperArm, Vector3 forearm, Vector3 thumb, Quaternion wristBend)
        {
            Vector3 elbow = body.Shoulder(1f) + upperArm.normalized * ArmPose.UpperArm;
            Vector3 wrist = elbow + forearm.normalized * ArmPose.Forearm;
            Quaternion turn = Quaternion.LookRotation(forearm, thumb) * wristBend * HandInForearm;
            return (elbow, wrist - turn * new Vector3(0f, -0.045f, -0.145f), turn);
        }

        static readonly object[] Poses =
        {
            new object[] { "hanging", new Vector3(0.1f, -1f, 0f), new Vector3(0f, -1f, 0.2f), Vector3.forward },
            new object[] { "at a table", new Vector3(0.1f, -1f, 0f), Vector3.forward, Vector3.up },
            new object[] { "pressing something down", new Vector3(0.35f, -0.9f, 0.1f), new Vector3(-0.15f, 0f, 1f), Vector3.left },
            new object[] { "pointing ahead", new Vector3(0.1f, -0.25f, 1f), new Vector3(0f, 0.05f, 1f), Vector3.up },
            new object[] { "out to the side", new Vector3(1f, -0.1f, 0f), new Vector3(1f, 0.05f, 0.1f), Vector3.up },
            new object[] { "at the mouth", new Vector3(0.2f, -0.9f, 0.35f), new Vector3(-0.35f, 0.85f, 0.35f), Vector3.back },
            new object[] { "holding a bar overhead", new Vector3(0.6f, 0.4f, 0.5f), new Vector3(-0.2f, 1f, 0.1f), Vector3.left },
            new object[] { "across the chest", new Vector3(0f, -0.55f, 0.8f), new Vector3(-1f, 0.1f, 0.25f), Vector3.up },
            new object[] { "drawing a bow", new Vector3(0.9f, 0f, -0.45f), new Vector3(-0.75f, 0.05f, 0.65f), new Vector3(-0.5f, 0.8f, 0f) },
            new object[] { "at the hip", new Vector3(0.35f, -0.7f, -0.6f), new Vector3(0f, -0.85f, 0.3f), Vector3.forward },
        };

        [TestCaseSource(nameof(Poses))]
        public void ElbowIsWhereItIsInKnownPoses(string name, Vector3 upperArm, Vector3 forearm, Vector3 thumb)
        {
            BodyEstimate body = Standing();
            Assert.Less(Off(Quaternion.identity), 0.12f, "straight wrist");
            foreach (Vector3 bend in new[] { new Vector3(25f, 0f, 0f), new Vector3(-25f, 0f, 0f), new Vector3(0f, 30f, 0f), new Vector3(0f, -30f, 0f) })
                Assert.Less(Off(Quaternion.Euler(bend)), 0.22f, "wrist bent by " + bend);

            float Off(Quaternion bend)
            {
                var real = Real(body, upperArm, forearm, thumb, bend);
                return Vector3.Distance(ArmPose.Solve(body, 1f, real.hand, real.turn).Elbow, real.elbow);
            }
        }

        [Test]
        public void TheArmAlwaysEndsAtTheHandAndTheElbowMovesAlong()
        {
            BodyEstimate body = Standing();
            int steps = 0;
            int fast = 0;
            for (float y = 0.5f; y < 2.2f; y += 0.1f)
            for (float x = -0.4f; x < 0.9f; x += 0.1f)
            {
                Vector3? before = null;
                for (float z = -0.3f; z < 0.8f; z += 0.01f)
                {
                    var hand = new Vector3(x, y, z);
                    ArmPose arm = ArmPose.Solve(body, 1f, hand, Quaternion.identity);
                    if (!arm.HoldsHand)
                    {
                        before = null;
                        continue;
                    }
                    Assert.Less(Vector3.Distance(arm.Wrist, hand + new Vector3(0f, -0.045f, -0.145f)), 0.001f);
                    float step = before.HasValue ? Vector3.Distance(before.Value, arm.Elbow) : 0f;
                    Assert.Less(step, 0.25f, "at " + hand);
                    steps++;
                    if (step > 0.04f)
                        fast++;
                    before = arm.Elbow;
                }
            }
            Assert.Less((float)fast / steps, 0.01f, "the elbow swings around in too many places");
        }

        [Test]
        public void LeftArmMirrorsTheRightOne()
        {
            BodyEstimate body = Standing();
            ArmPose right = ArmPose.Solve(body, 1f, new Vector3(0.3f, 1.2f, 0.4f), Quaternion.identity);
            ArmPose left = ArmPose.Solve(body, -1f, new Vector3(-0.3f, 1.2f, 0.4f), Quaternion.identity);
            Assert.Less(Vector3.Distance(Vector3.Scale(right.Elbow, new Vector3(-1f, 1f, 1f)), left.Elbow), 0.001f);
        }

        // Aiming at arm's length from a chair used to drop the arm: seen from there, everybody is short.
        [TestCase(1.6f)]
        [TestCase(1.4f)]
        [TestCase(1.36f)]
        [TestCase(1.2f)]
        [TestCase(1.1f)]
        public void AFullyStretchedArmIsNeverDropped(float eyes)
        {
            var body = new BodyEstimate();
            At(body, new Vector3(0f, eyes, 0f));
            // The longest arm of a tall player, with the shoulder pushed forward.
            foreach (Vector3 way in new[] { Vector3.forward, new Vector3(0.3f, -0.3f, 1f), new Vector3(0.2f, 0.6f, 1f), Vector3.right, new Vector3(-0.5f, 0f, 1f) })
            {
                Vector3 wrist = body.Shoulder(1f) + way.normalized * 0.8f;
                ArmPose arm = ArmPose.Solve(body, 1f, wrist - ArmPose.HandToWrist, Quaternion.identity);
                Assert.IsTrue(arm.HoldsHand, "towards " + way);
                Assert.Less(Vector3.Distance(arm.Wrist, wrist), 0.001f);
            }
        }

        [Test]
        public void MeasuredArmsAreAsLongAsMeasured()
        {
            BodyEstimate body = Standing();
            body.SetSize(1.6f, 0.65f);
            Vector3 wrist = body.Shoulder(1f) + Vector3.forward * 0.6f;
            ArmPose arm = ArmPose.Solve(body, 1f, wrist - ArmPose.HandToWrist, Quaternion.identity);
            Assert.AreEqual(0.65f, Vector3.Distance(arm.Shoulder, arm.Elbow) + Vector3.Distance(arm.Elbow, arm.Wrist), 0.002f);
        }

        [Test]
        public void AFarHandStretchesTheArmAndALostOneLetsItHang()
        {
            BodyEstimate body = Standing();
            Vector3 shoulder = body.Shoulder(1f);
            ArmPose far = ArmPose.Solve(body, 1f, shoulder + new Vector3(0.1f, 0f, 0.85f), Quaternion.identity);
            Assert.IsTrue(far.HoldsHand);
            Assert.Greater(Vector3.Distance(far.Shoulder, far.Elbow), ArmPose.UpperArm);

            ArmPose lost = ArmPose.Solve(body, 1f, Vector3.zero, Quaternion.identity);
            Assert.IsFalse(lost.HoldsHand);
            Assert.Less(lost.Wrist.y, body.Waist.y);
            Assert.Greater(lost.Wrist.y, 0.6f);
        }
    }
}
