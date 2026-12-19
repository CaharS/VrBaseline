using NUnit.Framework;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class ClimbFatigueTests
    {
        const float PlayerKg = 75f;
        const float RestKg = 40f;
        const float Endurance = 20f;

        static float After(float seconds, float strength, float load) =>
            ClimbFatigue.Step(strength, load, PlayerKg, RestKg, Endurance, seconds);

        [Test]
        public void OneHandHoldsTheFullWeightForTheEnduranceTime()
        {
            float load = ClimbFatigue.LoadPerHand(PlayerKg, 1);

            Assert.AreEqual(0.5f, After(Endurance * 0.5f, 1f, load), 1e-4f);
            Assert.AreEqual(0f, After(Endurance, 1f, load), 1e-4f);
        }

        [Test]
        public void TwoHandsRest() => Assert.Greater(After(5f, 0.5f, ClimbFatigue.LoadPerHand(PlayerKg, 2)), 0.5f);

        [Test]
        public void CarryingMoreTiresFaster() =>
            Assert.Less(After(5f, 1f, ClimbFatigue.LoadPerHand(PlayerKg + 20f, 1)), After(5f, 1f, ClimbFatigue.LoadPerHand(PlayerKg, 1)));

        [Test]
        public void FreeHandRecoversToFull() => Assert.AreEqual(1f, After(60f, 0f, ClimbFatigue.LoadPerHand(PlayerKg, 0)));
    }
}
