using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class JoystickTests
    {
        const float MaxAngle = 25f;

        static readonly Vector3 s_Knob = new Vector3(0f, 0.12f, 0f);

        [Test]
        public void ItLeansTheWayTheHandGoes()
        {
            Vector2 right = Joystick.LeanFor(s_Knob, s_Knob + new Vector3(0.02f, 0f, 0f), Vector2.zero, MaxAngle);
            Vector2 back = Joystick.LeanFor(s_Knob, s_Knob + new Vector3(0f, 0f, -0.02f), Vector2.zero, MaxAngle);

            Assert.AreEqual(9.46f, right.x, 0.1f);
            Assert.AreEqual(0f, right.y);
            Assert.AreEqual(0f, back.x);
            Assert.AreEqual(-9.46f, back.y, 0.1f);
        }

        // Taking it beside its middle, or while it still springs back, must not make it jump.
        [Test]
        public void TakingItDoesNotMoveIt()
        {
            var lean = new Vector2(12f, -7f);
            Vector3 beside = s_Knob + new Vector3(0.04f, 0.03f, -0.05f);

            Assert.AreEqual(lean, Joystick.LeanFor(beside, beside, lean, MaxAngle));
        }

        [Test]
        public void ItStopsAtItsEnds() =>
            Assert.AreEqual(new Vector2(MaxAngle, -MaxAngle), Joystick.LeanFor(s_Knob, new Vector3(0.5f, 0f, -0.5f), Vector2.zero, MaxAngle));

        [TestCase(0.1f, 0f)]
        [TestCase(-0.2f, 0f)]
        [TestCase(0.6f, 0.5f)]
        [TestCase(-1f, -1f)]
        public void ALittleLeaningDoesNothing(float value, float expected) =>
            Assert.AreEqual(expected, Joystick.PastDeadZone(value, 0.2f), 1e-4f);
    }
}
