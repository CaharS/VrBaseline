using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class CarTests
    {
        const float Step = 1f / 72f;

        static readonly CarSettings s_Settings = new CarSettings { speed = 2f, easeTime = 1f, brakeTime = 0.4f };

        static float After(float seconds, float speed, float throttle, bool brake = false)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
                speed = Car.Accelerate(s_Settings, speed, throttle, brake, Step);
            return speed;
        }

        [Test]
        public void ItReachesFullSpeedInItsTimeAndReversesSlower()
        {
            Assert.AreEqual(1f, After(0.5f, 0f, 1f), 0.02f);
            Assert.AreEqual(2f, After(1.1f, 0f, 1f), 1e-4f);
            Assert.AreEqual(-1f, After(1.1f, 0f, -1f), 1e-4f);
            Assert.AreEqual(1f, After(2f, 2f, 0.5f), 1e-4f, "half the stick is half the speed");
        }

        [Test]
        public void PullingBackBrakesBeforeItReverses()
        {
            Assert.AreEqual(0f, After(0.4f, 2f, -1f), 0.03f);
            Assert.AreEqual(0f, After(0.4f, 2f, 1f, true), 0.03f);
            Assert.Greater(After(0.4f, 2f, 0f), 1f, "let go, it rolls on");
        }

        [Test]
        public void ItTurnsOnlyWhileItMovesAndTheOtherWayInReverse()
        {
            Assert.AreEqual(0f, Car.TurnRate(1f, 0f, 0.13f, 120f));
            Assert.Greater(Car.TurnRate(1f, 0.1f, 0.13f, 120f), 0f);
            Assert.Less(Car.TurnRate(1f, -0.1f, 0.13f, 120f), 0f);
            Assert.AreEqual(120f * Mathf.Deg2Rad, Car.TurnRate(1f, 5f, 0.13f, 120f), 1e-4f, "fast corners stay comfortable");
            Assert.AreEqual(60f * Mathf.Deg2Rad, Car.TurnRate(0.5f, 5f, 0.13f, 120f), 1e-4f);
        }

        [Test]
        public void ALargerCarHasLargerWheels()
        {
            var settings = new CarSettings { size = Vector3.one, wheelRadius = 0.02f, springs = 0.01f, speed = 1f };
            settings.Scale(3f);

            Assert.AreEqual(Vector3.one * 3f, settings.size);
            Assert.AreEqual(0.06f, settings.wheelRadius, 1e-6f);
            Assert.AreEqual(0.03f, settings.springs, 1e-6f);
            Assert.AreEqual(1f, settings.speed, "how fast it is stays the author's choice");
        }
    }
}
