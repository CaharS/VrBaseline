using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class LauncherTests
    {
        [TestCase(1.3f)]
        [TestCase(1.8f)]
        public void LaunchVelocityLandsOnTargetAfterFlightTime(float time)
        {
            var from = new Vector3(18f, 1f, 6f);
            var to = new Vector3(0.4f, 1.7f, -0.3f);
            Vector3 gravity = Physics.gravity;

            Vector3 velocity = Launcher.LaunchVelocity(from, to, time, gravity);
            Vector3 landed = Launcher.PointAt(from, velocity, gravity, time);

            Assert.Less(Vector3.Distance(to, landed), 1e-4f);
        }

        [Test]
        public void WithoutGravityTheShotIsStraight()
        {
            Vector3 velocity = Launcher.LaunchVelocity(Vector3.zero, new Vector3(0f, 0f, 10f), 2f, Vector3.zero);

            Assert.AreEqual(new Vector3(0f, 0f, 5f), velocity);
        }

        [Test]
        public void TimeToHeightFindsTheDescendingCrossing()
        {
            var start = new Vector3(0f, 1f, 0f);
            var velocity = new Vector3(0f, 8f, 10f);
            Vector3 gravity = Physics.gravity;

            float time = Launcher.TimeToHeight(start.y, velocity.y, gravity.y, 0f);
            Vector3 end = Launcher.PointAt(start, velocity, gravity, time);

            Assert.Greater(time, velocity.y / -gravity.y);
            Assert.AreEqual(0f, end.y, 1e-4f);
        }

        [Test]
        public void TimeToHeightIsZeroWhenNeverReached()
        {
            Assert.AreEqual(0f, Launcher.TimeToHeight(0f, 1f, Physics.gravity.y, 5f));
            Assert.AreEqual(0f, Launcher.TimeToHeight(1f, 1f, 0f, 0f));
        }
    }
}
