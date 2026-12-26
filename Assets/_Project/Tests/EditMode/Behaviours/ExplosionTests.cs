using NUnit.Framework;
using VrBaseline.Behaviours.Effects;

namespace VrBaseline.Tests.Behaviours
{
    public class ExplosionTests
    {
        [Test]
        public void PushesLessTheFurtherAwayAndTheHeavierSomethingIs()
        {
            var settings = new ExplosionSettings { radius = 4f, strength = 10f };

            Assert.AreEqual(10f, Blasts.SpeedAt(0f, 4f, settings), 1e-4f);
            Assert.AreEqual(5f, Blasts.SpeedAt(2f, 4f, settings), 1e-4f);
            Assert.AreEqual(0f, Blasts.SpeedAt(5f, 4f, settings));
            Assert.Less(Blasts.SpeedAt(1f, 80f, settings), Blasts.SpeedAt(1f, 8f, settings));
            Assert.LessOrEqual(Blasts.SpeedAt(0f, 0.001f, settings), 15f);
        }

        [TestCase(0, 20)]
        [TestCase(120, 10)]
        [TestCase(240, 5)]
        public void ManyExplosionsShareTheirFire(int there, int expected) => Assert.AreEqual(expected, Blasts.PiecesFor(20, there, 240));
    }
}
