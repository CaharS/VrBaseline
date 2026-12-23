using System;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;

namespace VrBaseline.Tests.Authoring
{
    public class HandTurnTests
    {
        const float Frame = 1f / 72f;
        const float Reach = 0.4f;

        static readonly Pose s_Hand = new Pose(new Vector3(0.2f, 1.1f, 0.3f), Quaternion.Euler(20f, -30f, 0f));

        // Moves the hand for so long; the pose is that at a share of the way.
        static float Count(Func<float, Pose> pose, float seconds, bool hasTenths, out bool turned, out int ticks)
        {
            var turn = new HandTurn { HasTenths = hasTenths };
            turn.Begin(pose(0f), Reach, Vector3.right, Vector3.up);
            float total = 0f;
            ticks = 0;
            int frames = Mathf.CeilToInt(seconds / Frame);
            for (int i = 1; i <= frames; i++)
            {
                turn.Move(pose((float)i / frames), Frame);
                int count = turn.Take(out bool tenths);
                total += tenths ? count * 0.1f : count;
                ticks += Mathf.Abs(count);
            }
            turned = turn.IsTurning;
            return total;
        }

        static Pose Moved(Vector3 by) => new Pose(s_Hand.position + by, s_Hand.rotation);

        [Test]
        public void SlidingRightOrUpCountsUp()
        {
            Assert.Greater(Count(t => Moved(new Vector3(0.12f * t, 0f, 0f)), 0.6f, true, out _, out _), 2f);
            Assert.Greater(Count(t => Moved(new Vector3(0f, 0.12f * t, 0f)), 0.6f, true, out _, out _), 2f);
            Assert.Less(Count(t => Moved(new Vector3(-0.12f * t, 0f, 0f)), 0.6f, true, out _, out _), -2f);
            Assert.Less(Count(t => Moved(new Vector3(0f, -0.12f * t, 0f)), 0.6f, true, out _, out _), -2f);
        }

        [Test]
        public void OnlyTheFirstDirectionCounts()
        {
            // To the right, and then the same way down.
            Pose Path(float t) => Moved(new Vector3(0.12f * Mathf.Min(1f, 2f * t), -0.12f * Mathf.Max(0f, 2f * t - 1f), 0f));
            float right = Count(t => Path(t * 0.5f), 0.6f, false, out _, out _);
            Assert.AreEqual(right, Count(Path, 1.2f, false, out _, out _));
            Assert.Greater(right, 2f);
        }

        [Test]
        public void PressingTheTriggerIsNotTurning()
        {
            Pose Jerk(float t) => new Pose(s_Hand.position + new Vector3(0.004f, -0.006f, 0f) * t, s_Hand.rotation * Quaternion.Euler(1.5f * t, 1f * t, 4f * t));
            Assert.AreEqual(0f, Count(Jerk, 0.15f, true, out bool turned, out _));
            Assert.IsFalse(turned);
        }

        [Test]
        public void TurningTheWristClockwiseCountsUp()
        {
            Assert.Greater(Count(t => new Pose(s_Hand.position, s_Hand.rotation * Quaternion.Euler(0f, 0f, -60f * t)), 0.6f, true, out _, out _), 1.5f);
            Assert.Less(Count(t => new Pose(s_Hand.position, s_Hand.rotation * Quaternion.Euler(0f, 0f, 60f * t)), 0.6f, true, out _, out _), -1.5f);
        }

        // The ray points down from the forearm it turns with, so it swings to the other side.
        [TestCase(-25f)]
        [TestCase(25f)]
        public void AWristThatSwingsTheRayAroundStillTurns(float tilt)
        {
            Vector3 forearm = s_Hand.rotation * Quaternion.Euler(tilt, 0f, 0f) * Vector3.forward;
            Vector3 elbow = s_Hand.position - forearm * 0.25f + Vector3.down * 0.03f;
            Pose Path(float t, float degrees)
            {
                Quaternion turn = Quaternion.AngleAxis(-degrees * t, forearm);
                return new Pose(elbow + turn * (s_Hand.position - elbow), turn * s_Hand.rotation);
            }
            Assert.Greater(Count(t => Path(t, 60f), 0.6f, true, out _, out _), 1.5f);
            Assert.Less(Count(t => Path(t, -60f), 0.6f, true, out _, out _), -1.5f);
        }

        [Test]
        public void BendingTheWristIsSliding()
        {
            Pose Path(float t) => new Pose(s_Hand.position, Quaternion.Euler(0f, 20f * t, 5f * t) * s_Hand.rotation);
            Assert.Greater(Count(Path, 0.6f, true, out _, out _), 2f);
        }

        [Test]
        public void ASlowHandIsFineAndAFastOneGoesFar()
        {
            float slow = Count(t => Moved(new Vector3(0.1f * t, 0f, 0f)), 2.5f, true, out _, out int ticks);
            float fast = Count(t => Moved(new Vector3(0.1f * t, 0f, 0f)), 0.12f, true, out _, out _);
            Assert.Less(slow, 1.6f);
            Assert.GreaterOrEqual(ticks, 8);
            Assert.Greater(fast, 3f * slow);
            // Lists have no tenths, and still move with a slow hand.
            Assert.GreaterOrEqual(Count(t => Moved(new Vector3(0.1f * t, 0f, 0f)), 2.5f, false, out _, out _), 3f);
        }

        [Test]
        public void AHandThatStopsOrShakesChangesNothing()
        {
            float Total(float rest) => Count(t =>
            {
                float s = t * (0.5f + rest);
                Vector3 shake = s < 0.5f ? Vector3.zero : new Vector3(0.0008f * Mathf.Sin(s * 60f), 0f, 0f);
                return Moved(new Vector3(0.1f * Mathf.Min(1f, s / 0.5f), 0f, 0f) + shake);
            }, 0.5f + rest, true, out _, out _);
            Assert.AreEqual(Total(0.02f), Total(3f), 0.21f);
        }
    }
}
