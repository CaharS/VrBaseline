using NUnit.Framework;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Tests.Core
{
    public class LoudnessTests
    {
        [TearDown]
        public void TearDown()
        {
            Loudness.Hush = 0f;
            Loudness.Volume = 1f;
        }

        // A fall hushes everything and gives it back, and must not give back more than there was.
        [Test]
        public void AMomentOfSilenceEndsAtThePlayersOwnVolume()
        {
            Loudness.Volume = 0.5f;
            float before = AudioListener.volume;
            Loudness.Hush = 1f;
            Assert.AreEqual(0f, AudioListener.volume);
            Loudness.Volume = 0.6f;
            Assert.AreEqual(0f, AudioListener.volume, "still silent");
            Loudness.Volume = 0.5f;
            Loudness.Hush = 0f;

            Assert.AreEqual(before, AudioListener.volume);
            Assert.That(before, Is.InRange(0.1f, 0.4f), "half sounds like half");
        }

        [Test]
        public void ItStaysBetweenNothingAndEverything()
        {
            Loudness.Volume = -1f;
            Assert.AreEqual(0f, AudioListener.volume);
            Loudness.Volume = 7f;
            Assert.AreEqual(1f, AudioListener.volume);
        }
    }
}
