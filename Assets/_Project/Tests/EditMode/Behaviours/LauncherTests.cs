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
            Vector3 landed = from + velocity * time + 0.5f * time * time * gravity;

            Assert.Less(Vector3.Distance(to, landed), 1e-4f);
        }

        [Test]
        public void WithoutGravityTheShotIsStraight()
        {
            Vector3 velocity = Launcher.LaunchVelocity(Vector3.zero, new Vector3(0f, 0f, 10f), 2f, Vector3.zero);

            Assert.AreEqual(new Vector3(0f, 0f, 5f), velocity);
        }
    }
}
