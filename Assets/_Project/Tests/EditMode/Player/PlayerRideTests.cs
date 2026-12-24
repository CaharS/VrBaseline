using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class PlayerRideTests
    {
        [Test]
        public void SlowTurnsAddUp()
        {
            Quaternion step = Quaternion.AngleAxis(-0.01f, Vector3.up);
            float turned = 0f;
            for (int i = 0; i < 1000; i++)
                turned += PlayerRide.Yaw(step);
            Assert.AreEqual(-10f, turned, 0.05f);
        }

        [Test]
        public void TiltingDoesNotTurnThePlayer()
        {
            Assert.AreEqual(0f, PlayerRide.Yaw(Quaternion.AngleAxis(20f, Vector3.right)), 0.01f);
            Assert.AreEqual(90f, PlayerRide.Yaw(Quaternion.Euler(0f, 90f, 0f)), 0.01f);
            Assert.AreEqual(-90f, PlayerRide.Yaw(Quaternion.Euler(0f, 270f, 0f)), 0.01f);
        }
    }
}
