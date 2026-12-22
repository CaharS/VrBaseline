using NUnit.Framework;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class MechanismTests
    {
        const float Step = 1f / 72f;

        [Test]
        public void AReleasedDoorGlidesOnAndStops()
        {
            float position = Run(new MechanismSettings { min = 0f, max = 100f, glide = 1.2f }, 20f, 60f, 2f, out float speed);

            // A third of the glide time at full speed is how far it gets.
            Assert.AreEqual(20f + 60f * 1.2f / 3f, position, 1.5f);
            Assert.AreEqual(0f, speed);
        }

        [Test]
        public void GlidingEndsAtTheLimit()
        {
            float position = Run(new MechanismSettings { min = 0f, max = 100f, glide = 3f }, 90f, 300f, 1f, out float speed);

            Assert.AreEqual(100f, position);
            Assert.AreEqual(0f, speed);
        }

        [Test]
        public void WithoutGlideItStaysWhereItWasLeft()
        {
            float position = Run(new MechanismSettings { min = 0f, max = 100f }, 20f, 300f, 0.5f, out float speed);

            Assert.AreEqual(20f, position);
            Assert.AreEqual(0f, speed);
        }

        static float Run(MechanismSettings settings, float position, float released, float seconds, out float speed)
        {
            speed = released;
            for (float t = 0f; t < seconds; t += Step)
                position = Mechanism.Glide(settings, position, ref speed, Step);
            return position;
        }
    }
}
