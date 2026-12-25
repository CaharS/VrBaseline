using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class FootworkTests
    {
        const float Frame = 1f / 72f;

        // A player with the arms hanging, on ground that a test can shape.
        class Walker
        {
            public readonly BodyEstimate Body = new BodyEstimate();
            public readonly Footwork Feet;
            public System.Func<Vector3, float?> Ground = at => 0f;
            public Pose Rig = Pose.identity;
            public Vector3 Eyes = new Vector3(0f, 1.6f, 0f);
            public Quaternion Look = Quaternion.identity;
            public LegSupport Support = LegSupport.Ground;
            public float SeatFloor;
            public ClimbingHands Hands;
            public readonly Vector3[] Last = new Vector3[2];

            public Walker() => Feet = new Footwork(Find);

            // As the real one: only near the floor of the rig.
            bool Find(Vector3 at, out float height)
            {
                float? found = Ground(at);
                height = found ?? at.y;
                return found.HasValue && found.Value < at.y + 0.4f && found.Value > at.y - 0.35f;
            }

            public void Step()
            {
                Body.Move(Eyes, Look, Eyes + Look * new Vector3(-0.25f, -0.85f, 0.1f), Look, Eyes + Look * new Vector3(0.25f, -0.85f, 0.1f), Look, Frame);
                Last[0] = Ankle(0);
                Last[1] = Ankle(1);
                Feet.Move(Body, Rig, Support, SeatFloor, Frame, Hands);
            }

            public void Wait(float seconds)
            {
                for (float t = 0f; t < seconds; t += Frame)
                    Step();
            }

            public Vector3 Ankle(int i) => Feet.Ankle(i == 0 ? -1f : 1f).position;
            public bool Stands(int i) => Vector3.Distance(Ankle(i), Last[i]) < 0.0001f;
            public Vector3 Middle => (Ankle(0) + Ankle(1)) * 0.5f;
        }

        [Test]
        public void StandingStillTheFeetStayBesideEachOther()
        {
            var walker = new Walker();
            walker.Wait(2f);
            Assert.AreEqual(0.2f, Vector3.Distance(walker.Ankle(0), walker.Ankle(1)), 0.01f);
            Assert.Less(walker.Ankle(0).x, walker.Ankle(1).x);
            Assert.AreEqual(LegPose.AnkleHeight, walker.Ankle(0).y, 0.001f);
            Assert.IsTrue(walker.Stands(0) && walker.Stands(1));
        }

        [Test]
        public void TheFeetStayRealTurnsOnALongRide()
        {
            var walker = new Walker();
            walker.Wait(1f);
            // Standing in a cart that keeps turning, for two minutes.
            Quaternion turn = Quaternion.AngleAxis(30f * Frame, Vector3.up);
            for (float t = 0f; t < 120f; t += Frame)
            {
                walker.Feet.Ride(new Pose(Vector3.zero, turn));
                walker.Rig = new Pose(Vector3.zero, Quaternion.Normalize(turn * walker.Rig.rotation));
                walker.Step();
            }
            Quaternion foot = walker.Feet.Ankle(-1f).rotation;
            // Unity refuses to draw with one that is further off.
            Assert.AreEqual(1f, Quaternion.Dot(foot, foot), 0.000002f);
        }

        [Test]
        public void SwayingAndNoddingDoesNotMoveTheFeet()
        {
            var walker = new Walker();
            walker.Wait(1f);
            Vector3 left = walker.Ankle(0);
            for (float t = 0f; t < 6f; t += Frame)
            {
                walker.Eyes = new Vector3(0.05f * Mathf.Sin(t * 2f), 1.6f, 0.04f * Mathf.Sin(t * 3f));
                walker.Step();
                Assert.AreEqual(0f, Vector3.Distance(left, walker.Ankle(0)), 0.0001f);
            }
        }

        // The rig moves over the ground: whatever foot stands does not slide, and one always stands.
        [TestCase(0f, 0.5f)]
        [TestCase(0f, 2f)]
        [TestCase(90f, 1.5f)]
        [TestCase(180f, 1.5f)]
        [TestCase(-45f, 2f)]
        public void WalkingAlternatesTheFeetWithoutSliding(float direction, float speed)
        {
            var walker = new Walker();
            walker.Wait(0.5f);
            Vector3 way = Quaternion.Euler(0f, direction, 0f) * Vector3.forward * speed;
            var landed = new List<int>();
            var stood = new[] { true, true };
            float setOff = 0f;
            float worst = 0f;
            for (float t = 0f; t < 4f; t += Frame)
            {
                walker.Rig.position += way * Frame;
                walker.Step();
                if (t > 0.7f)
                    Assert.IsTrue(walker.Stands(0) || walker.Stands(1), "both feet in the air at " + t);
                for (int i = 0; i < 2; i++)
                {
                    bool stands = walker.Stands(i);
                    if (stands && !stood[i])
                        landed.Add(i);
                    stood[i] = stands;
                    Vector3 off = walker.Ankle(i) - walker.Rig.position;
                    off.y = 0f;
                    if (t < 1f)
                        setOff = Mathf.Max(setOff, off.magnitude);
                    else
                        worst = Mathf.Max(worst, off.magnitude);
                }
            }
            Assert.Greater(landed.Count, 5);
            for (int i = 2; i < landed.Count; i++)
                Assert.AreNotEqual(landed[i - 1], landed[i], "the same foot twice");
            Assert.Less(setOff, 0.7f);
            Assert.Less(worst, 0.5f);

            walker.Wait(2f);
            Assert.IsTrue(walker.Stands(0) && walker.Stands(1));
            Assert.Less(Vector3.Distance(walker.Middle, walker.Rig.position + new Vector3(0f, LegPose.AnkleHeight, 0f)), 0.12f);
        }

        [Test]
        public void TurningOnTheSpotBringsTheFeetAlong()
        {
            var walker = new Walker();
            walker.Wait(0.5f);
            for (float yaw = 0f; yaw < 180f; yaw += 1f)
            {
                walker.Look = Quaternion.Euler(0f, yaw, 0f);
                walker.Step();
            }
            walker.Wait(2f);
            Vector3 across = walker.Ankle(1) - walker.Ankle(0);
            Assert.Less(Vector3.Angle(across, walker.Body.Facing * Vector3.right), 25f);
        }

        [Test]
        public void SnapTurnsAndTeleportsTakeTheFeetAlongAtOnce()
        {
            var walker = new Walker();
            walker.Wait(1f);
            Vector3 left = Quaternion.Inverse(walker.Rig.rotation) * (walker.Ankle(0) - walker.Rig.position);
            foreach (Pose next in new[] { new Pose(Vector3.zero, Quaternion.Euler(0f, 45f, 0f)), new Pose(new Vector3(5f, 0f, 3f), Quaternion.Euler(0f, 45f, 0f)) })
            {
                walker.Rig = next;
                walker.Step();
                Vector3 now = Quaternion.Inverse(next.rotation) * (walker.Ankle(0) - next.position);
                Assert.Less(Vector3.Distance(left, now), 0.001f);
            }
        }

        [Test]
        public void OnStairsEachFootStandsOnAStep()
        {
            var walker = new Walker { Ground = at => Mathf.Max(0f, Mathf.Floor(at.z / 0.3f)) * 0.17f };
            walker.Wait(0.5f);
            for (float t = 0f; t < 4f; t += Frame)
            {
                Vector3 at = walker.Rig.position + new Vector3(0f, 0f, 0.6f * Frame);
                at.y = Mathf.Max(0f, Mathf.Floor(at.z / 0.3f)) * 0.17f;
                walker.Rig.position = at;
                walker.Step();
                for (int i = 0; i < 2; i++)
                {
                    Vector3 ankle = walker.Ankle(i);
                    if (walker.Stands(i))
                        Assert.AreEqual(Mathf.Max(0f, Mathf.Floor(ankle.z / 0.3f)) * 0.17f + LegPose.AnkleHeight, ankle.y, 0.002f);
                }
            }
        }

        // Half as wide as the feet usually stand apart, and it ends ahead.
        [Test]
        public void OnANarrowPlankTheFeetFindIt()
        {
            var walker = new Walker { Ground = at => Mathf.Abs(at.x) < 0.05f && at.z < 1f ? 0f : (float?)null };
            for (float t = 0f; t < 1.8f; t += Frame)
            {
                walker.Rig.position += new Vector3(0f, 0f, 0.5f * Frame);
                walker.Step();
            }
            walker.Wait(1f);
            for (int i = 0; i < 2; i++)
            {
                Assert.Less(Mathf.Abs(walker.Ankle(i).x), 0.05f);
                Assert.LessOrEqual(walker.Ankle(i).z, 1f);
            }
        }

        [Test]
        public void WithoutGroundTheLegsHangAndThenLand()
        {
            var walker = new Walker();
            walker.Wait(0.5f);
            for (float t = 0f; t < 2f; t += Frame)
            {
                walker.Rig.position += new Vector3(0f, 0.5f * Frame, 0f);
                walker.Step();
            }
            Vector3 hip = walker.Rig.position + LegPose.HipOf(walker.Body, -1f);
            Assert.Less(walker.Ankle(0).y, hip.y - 0.6f);
            Assert.Greater(walker.Ankle(0).y, 0.8f);
            Assert.Less(walker.Ankle(0).z, -0.05f);

            walker.Rig.position = new Vector3(0f, 0f, 0f);
            walker.Wait(1f);
            Assert.AreEqual(LegPose.AnkleHeight, walker.Ankle(0).y, 0.001f);
            Assert.IsTrue(walker.Stands(0) && walker.Stands(1));
        }

        [Test]
        public void ClimbingTheFeetLeaveTheGroundOneByOneAndStandAgainBelow()
        {
            var walker = new Walker();
            walker.Wait(0.5f);
            walker.Support = LegSupport.Hands;
            walker.Hands = new ClimbingHands { Left = new Vector3(-0.2f, 1.5f, 0.4f), Right = new Vector3(0.2f, 1.5f, 0.4f), LeftHolds = true, RightHolds = true };
            walker.Wait(0.3f);
            Assert.AreEqual(LegPose.AnkleHeight, walker.Ankle(0).y, 0.001f, "holding on while standing");
            for (float t = 0f; t < 1.2f; t += Frame)
            {
                Vector3 pull = new Vector3(0f, 0.4f * Frame, 0f);
                walker.Rig.position += pull;
                walker.Hands.Left -= pull;
                walker.Hands.Right -= pull;
                walker.Step();
                Assert.IsTrue(walker.Stands(0) || walker.Stands(1), "both at once at " + t);
            }
            Assert.Greater(walker.Middle.y, 0.25f);
            walker.Rig.position = Vector3.zero;
            walker.Wait(1f);
            Assert.AreEqual(LegPose.AnkleHeight, walker.Ankle(0).y, 0.001f);
            Assert.IsTrue(walker.Stands(0) && walker.Stands(1));
        }

        [TestCase(0.2f, 0.275f)]
        [TestCase(-1f, 0.1f)]
        public void OnASeatTheFeetAreAheadOnTheFloorOrHang(float floor, float height)
        {
            var walker = new Walker { Support = LegSupport.Seat, SeatFloor = floor, Eyes = new Vector3(0f, 1.2f, 0f) };
            walker.Wait(8f);
            Assert.Greater(walker.Ankle(0).z - walker.Body.Waist.z, 0.3f);
            Assert.AreEqual(height, walker.Ankle(0).y, 0.05f);
            // They ride along.
            walker.Rig = new Pose(new Vector3(0.1f, 0f, 0f), Quaternion.Euler(0f, 3f, 5f));
            Vector3 before = walker.Last[0];
            walker.Step();
            Assert.Less(Vector3.Distance(walker.Rig.position + walker.Rig.rotation * before, walker.Ankle(0)), 0.02f);
        }

        [Test]
        public void OnARealChairTheFeetGoAheadOnlyOnceThePlayerSits()
        {
            var walker = new Walker();
            walker.Wait(1f);
            float before = walker.Middle.z - walker.Body.Waist.z;
            walker.Eyes = new Vector3(0f, 1.2f, 0f);
            walker.Wait(15f);
            Assert.AreEqual(1f, walker.Body.Sitting, 0.05f);
            Assert.Greater(walker.Middle.z - walker.Body.Waist.z, before + 0.25f);
            walker.Eyes = new Vector3(0f, 1.6f, 0f);
            walker.Wait(3f);
            Assert.AreEqual(0f, walker.Body.Sitting);
            Assert.AreEqual(before, walker.Middle.z - walker.Body.Waist.z, 0.1f);
        }
    }
}
