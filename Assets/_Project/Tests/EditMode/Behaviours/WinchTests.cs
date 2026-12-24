using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class WinchTests
    {
        const float Step = 1f / 72f;

        static float Swung(float damping, float seconds)
        {
            Vector3 position = new Vector3(3f, -8f, 0f);
            Vector3 velocity = Vector3.zero;
            float farthest = 0f;
            for (float time = 0f; time < seconds; time += Step)
            {
                Winch.Swing(Vector3.zero, Vector3.zero, position.magnitude, 0f, damping, Step, ref position, ref velocity);
                if (time > seconds - 7f)
                    farthest = Mathf.Max(farthest, Mathf.Abs(position.x));
            }
            return farthest;
        }

        [Test]
        public void TheHookSwingsLessAndLess()
        {
            Assert.Less(Swung(1f, 14f), 0.1f);
            Assert.Greater(Swung(0f, 14f), 2f, "a free rope keeps swinging");
        }

        [Test]
        public void TheHookFallsUntilTheRopeIsTight()
        {
            Vector3 position = new Vector3(0f, -1f, 0f);
            Vector3 velocity = Vector3.zero;
            for (float time = 0f; time < 3f; time += Step)
                Winch.Swing(Vector3.zero, Vector3.zero, 5f, 0f, 1f, Step, ref position, ref velocity);

            Assert.Less(Vector3.Distance(new Vector3(0f, -5f, 0f), position), 0.01f);
            Assert.Less(velocity.magnitude, 0.2f);
        }

        [Test]
        public void TheHookGoesDownAsFastAsTheRope()
        {
            const float speed = 1.6f;
            Vector3 position = new Vector3(0f, -2f, 0f);
            Vector3 velocity = Vector3.zero;
            float slowest = float.MaxValue, fastest = 0f;
            for (int i = 1; i <= 144; i++)
            {
                float before = position.y;
                Winch.Swing(Vector3.zero, Vector3.zero, 2f + speed * Step * i, speed, 1f, Step, ref position, ref velocity);
                if (i <= 72)
                    continue;
                slowest = Mathf.Min(slowest, (before - position.y) / Step);
                fastest = Mathf.Max(fastest, (before - position.y) / Step);
            }
            Assert.AreEqual(speed, slowest, 0.01f);
            Assert.AreEqual(speed, fastest, 0.01f);
        }

        [TestCase(5f, 5f, 5f, TestName = "tight rope stays")]
        [TestCase(8f, 5f, 5.25f, TestName = "a standing load does not get more rope")]
        [TestCase(5f, 7f, 6.97f, TestName = "a load that is stuck pulls the rope out")]
        [TestCase(5f, 30f, 20f, TestName = "never longer than the rope is")]
        [TestCase(1f, 0.1f, 1f, TestName = "never shorter than the shortest")]
        public void TheRopeGivesWay(float length, float distance, float expected) =>
            Assert.AreEqual(expected, Winch.RopeFor(length, distance, 0.03f, 1f, 20f), 1e-4f);
    }
}
