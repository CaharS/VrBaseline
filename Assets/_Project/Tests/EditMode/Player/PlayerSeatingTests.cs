using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class PlayerSeatingTests
    {
        [Test]
        public void ASlightTiltOfTheStickDoesNothingAndAFullOneEverything()
        {
            Assert.AreEqual(Vector2.zero, PlayerSeating.PastDeadZone(new Vector2(0.08f, -0.08f)));
            Assert.AreEqual(1f, PlayerSeating.PastDeadZone(Vector2.up).y, 1e-4f);
            Assert.AreEqual(1f, PlayerSeating.PastDeadZone(new Vector2(0.8f, 0.8f)).magnitude, 1e-4f);
            Assert.Less(PlayerSeating.PastDeadZone(new Vector2(0f, 0.13f)).y, 0.02f);
        }

        // Each axis with a dead zone of its own would pull a slanted stick towards the nearest axis.
        [Test]
        public void TheDeadZoneDoesNotBendTheDirection()
        {
            var stick = new Vector2(0.15f, 0.6f);
            Assert.Less(Vector2.Angle(stick, PlayerSeating.PastDeadZone(stick)), 0.01f);
        }

        [TestCase(0f)]
        [TestCase(-60f)]
        [TestCase(40f)]
        [TestCase(85f)]
        [TestCase(-88f)]
        public void AheadIsWhereThePlayerLooksHoweverSteeply(float pitch) =>
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 70f, 0f), PlayerSeating.Ahead(Quaternion.Euler(pitch, 70f, 0f))), 0.1f);
    }
}
