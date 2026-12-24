using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class GimbalTests
    {
        const float Frame = 1f / 72f;

        Gimbal _gimbal;

        [SetUp]
        public void SetUp()
        {
            _gimbal = new Gimbal();
            _gimbal.Reset(0f);
        }

        bool Hold(Vector2 stick, bool trigger, float seconds, float ahead = 0f)
        {
            bool taken = false;
            for (float t = 0f; t < seconds; t += Frame)
            {
                taken = _gimbal.Take(stick, trigger);
                _gimbal.Follow(ahead, Frame);
            }
            return taken;
        }

        Vector3 Looks => _gimbal.Rotation * Vector3.forward;

        [Test]
        public void WithoutTheTriggerTheStickIsTheDrones()
        {
            Assert.IsFalse(Hold(Vector2.right, false, 1f));
            Assert.AreEqual(0f, Vector3.Angle(Vector3.forward, Looks), 0.1f);
        }

        [Test]
        public void TheTriggerGivesTheStickToTheCameraAndItStaysWhereItWasAimed()
        {
            Assert.IsTrue(Hold(Vector2.right, true, 1f));
            Hold(Vector2.zero, false, 2f);
            Assert.AreEqual(90f, Vector3.SignedAngle(Vector3.forward, Looks, Vector3.up), 2f);

            Hold(Vector2.zero, false, 2f, 40f);
            Assert.AreEqual(130f, Vector3.SignedAngle(Vector3.forward, Looks, Vector3.up), 2f, "it turns along with the drone");
        }

        [Test]
        public void ItKeepsTheStickUntilThatIsLetGo()
        {
            Hold(Vector2.right, true, 0.5f);
            Assert.IsTrue(Hold(Vector2.right, false, 0.1f), "the trigger came up first");
            Assert.IsFalse(Hold(Vector2.zero, false, 0.1f));
            Assert.IsFalse(Hold(Vector2.right, false, 0.1f));
        }

        [Test]
        public void ItLooksStraightDownAndNoFurtherAndStaysLevel()
        {
            Hold(new Vector2(0.4f, -1f), true, 4f);
            Assert.AreEqual(-1f, Looks.y, 0.001f);

            Hold(Vector2.up, true, 5f);
            Assert.AreEqual(45f, Mathf.Asin(Looks.y) * Mathf.Rad2Deg, 0.5f);
            Assert.AreEqual(0f, (_gimbal.Rotation * Vector3.right).y, 1e-4f);
        }

        [Test]
        public void ATapLooksAheadAgain()
        {
            Hold(new Vector2(1f, -1f), true, 1f);
            Hold(Vector2.zero, false, 0.5f);
            Hold(Vector2.zero, true, 0.1f);
            Hold(Vector2.zero, false, 2f);
            Assert.AreEqual(0f, Vector3.Angle(Vector3.forward, Looks), 0.5f);
        }

        // A finger takes its time, and the thumb on the stick is never quite still.
        [TestCase(0.4f, 0f, 0f)]
        [TestCase(0.15f, 0.2f, 0f)]
        [TestCase(0.4f, 0.2f, 0.2f)]
        public void ATapOfARealHandCountsAsWell(float seconds, float thumb, float thumbAfter)
        {
            Hold(new Vector2(1f, -1f), true, 1f);
            Hold(Vector2.zero, false, 0.5f);
            Hold(new Vector2(thumb, thumb * 0.5f), true, seconds);
            Hold(new Vector2(thumbAfter, 0f), false, 2f);
            Assert.AreEqual(0f, Vector3.Angle(Vector3.forward, Looks), 0.5f);
        }

        [Test]
        public void HoldingTheTriggerForLongIsNoTap()
        {
            Hold(Vector2.right, true, 1f);
            Hold(Vector2.zero, false, 0.5f);
            Hold(Vector2.zero, true, 1f);
            Hold(Vector2.zero, false, 2f);
            Assert.AreEqual(90f, Vector3.Angle(Vector3.forward, Looks), 2f);
        }
    }
}
