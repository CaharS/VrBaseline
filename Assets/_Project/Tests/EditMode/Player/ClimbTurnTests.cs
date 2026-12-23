using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class ClimbTurnTests
    {
        static Vector3 Hands(float degrees, float apart = 0.4f, float higher = 0f) =>
            Quaternion.Euler(0f, degrees, 0f) * Vector3.right * apart + Vector3.up * higher;

        static float Swing(ref ClimbTurn turn, float from, float to)
        {
            float total = 0f;
            for (int i = 0; i <= 50; i++)
                total += turn.Step(Hands(Mathf.Lerp(from, to, i / 50f), 0.4f, i * 0.01f));
            return total;
        }

        [TestCase(40f)]
        [TestCase(-40f)]
        [TestCase(200f)]
        public void BodyTurnsAgainstTheHands(float degrees)
        {
            var turn = new ClimbTurn();

            Assert.AreEqual(-Mathf.Sign(degrees) * (Mathf.Abs(degrees) - ClimbTurn.Slack), Swing(ref turn, 0f, degrees), 0.01f);
        }

        [Test]
        public void PullingUpDoesNotTurn()
        {
            var turn = new ClimbTurn();

            Assert.AreEqual(0f, Swing(ref turn, 10f, 12f));
        }

        [Test]
        public void HandsAboveEachOtherDoNotTurn()
        {
            var turn = new ClimbTurn();
            float total = 0f;
            for (int i = 0; i < 36; i++)
                total += turn.Step(Hands(i * 10f, 0.08f, 0.5f));
            // Apart again, they start from here.
            total += turn.Step(Hands(120f));

            Assert.AreEqual(0f, total);
        }

        [Test]
        public void NewGripStartsAnew()
        {
            var turn = new ClimbTurn();
            turn.Step(Hands(0f));
            turn.Reset();

            Assert.AreEqual(0f, turn.Step(Hands(90f)));
        }
    }
}
