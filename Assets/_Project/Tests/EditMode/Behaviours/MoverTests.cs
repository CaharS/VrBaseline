using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class MoverTests
    {
        const float Step = 1f / 72f;

        static MoverSettings Trolley() => new MoverSettings { motion = MechanismMotion.Slide, min = 0f, max = 10f, speed = 2f, easeTime = 1f };

        [Test]
        public void ItGetsUpToSpeedSoftly()
        {
            float speed = 0f;
            float position = 0f;
            for (int i = 0; i < 36; i++)
                position = Mover.Move(Trolley(), false, position, 1f, ref speed, Step);

            Assert.AreEqual(1f, speed, 0.01f);
            Assert.AreEqual(0.25f, position, 0.02f);
        }

        // A load on a rope would swing for a long time after a sudden stop.
        [TestCase(1f, 10f)]
        [TestCase(-1f, 0f)]
        public void ItSlowsDownBeforeItsEnd(float wanted, float end)
        {
            float speed = 0f;
            float position = 5f;
            float hardest = 0f;
            for (float time = 0f; time < 6f; time += Step)
            {
                float before = speed;
                position = Mover.Move(Trolley(), false, position, wanted, ref speed, Step);
                hardest = Mathf.Max(hardest, Mathf.Abs(speed - before) / Step);
            }

            Assert.AreEqual(end, position);
            Assert.AreEqual(0f, speed);
            // The last step may take twice the usual 2; a sudden stop would be 144.
            Assert.Less(hardest, 5f);
        }

        [Test]
        public void ItComesBackFromItsEnd()
        {
            float speed = 0f;
            float position = 10f;
            for (float time = 0f; time < 2f; time += Step)
                position = Mover.Move(Trolley(), false, position, -1f, ref speed, Step);

            Assert.AreEqual(7f, position, 0.05f);
        }

        [Test]
        public void WithoutAnEndItGoesRoundAndRound()
        {
            var settings = new MoverSettings { endless = true, speed = 90f, easeTime = 0f };
            float speed = 0f;
            float position = 350f;
            for (int i = 0; i < 72; i++)
                position = Mover.Move(settings, true, position, 1f, ref speed, Step);

            Assert.AreEqual(80f, position, 0.1f);
        }

        [Test]
        public void ATramWaitsAndGoesBack()
        {
            var settings = new MoverSettings { max = 10f, speed = 2f, easeTime = 1f, returns = true, wait = 3f };
            float speed = 0f, position = 0f, wanted = 1f, waited = 0f, arrived = -1f, left = -1f;
            for (float time = 0f; time < 12f && left < 0f; time += Step)
            {
                wanted = Mover.Wanted(settings, position, speed, wanted, ref waited, Step);
                position = Mover.Move(settings, false, position, wanted, ref speed, Step);
                if (arrived < 0f && position == settings.max)
                    arrived = time;
                else if (arrived >= 0f && speed < 0f)
                    left = time;
            }
            Assert.Greater(arrived, 0f);
            Assert.AreEqual(3f, left - arrived, 0.1f);
        }
    }
}
