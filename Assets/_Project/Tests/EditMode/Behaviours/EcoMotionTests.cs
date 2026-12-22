using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class EcoMotionTests
    {
        static readonly Vector3 s_Up = Vector3.up;

        [Test]
        public void RollingIsBraked() =>
            Assert.Greater(EcoMotion.DampingFor(Vector3.right * 10f, s_Up * 0.1f, s_Up), 1f);

        [Test]
        public void SlowRollingIsBrakedMoreButNeverHeldBack()
        {
            float fast = EcoMotion.DampingFor(Vector3.right * 20f, s_Up * 0.1f, s_Up);
            float slow = EcoMotion.DampingFor(Vector3.right * 1f, s_Up * 0.1f, s_Up);
            float almostStill = EcoMotion.DampingFor(Vector3.right * 0.001f, s_Up * 0.1f, s_Up);

            Assert.Greater(slow, fast);
            Assert.LessOrEqual(almostStill, 8f);
        }

        [Test]
        public void TippingOverIsLeftAlone() =>
            Assert.AreEqual(0f, EcoMotion.DampingFor(Vector3.right * 2f, new Vector3(0f, 0.25f, 0.2f), s_Up));

        [Test]
        public void LyingCylinderRollsWhereverItTouches() =>
            Assert.Greater(EcoMotion.DampingFor(Vector3.right * 5f, new Vector3(0.3f, 0.04f, 0f), s_Up), 1f);

        [Test]
        public void SpinningInPlaceIsBraked() =>
            Assert.Greater(EcoMotion.DampingFor(s_Up * 5f, s_Up * 0.1f, s_Up), 1f);
    }
}
