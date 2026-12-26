using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Authoring
{
    public class SkyMoodsTests
    {
        [Test]
        public void OnlyTheChosenMoodIsShownAsChosen()
        {
            foreach (SkyMoods.Mood mood in SkyMoods.All)
            {
                var environment = new EnvironmentData { sunRotation = new Vector3(10f, 120f, 0f) };

                SkyMoods.Apply(mood, environment);

                Assert.AreEqual(120f, environment.sunRotation.y, "where the sun stands stays");
                CollectionAssert.AreEqual(new[] { mood.Name }, SkyMoods.All.Where(other => SkyMoods.IsNow(other, environment)).Select(other => other.Name));
            }
        }

        [Test]
        public void ANewExperienceBeginsWithDay() => Assert.IsTrue(SkyMoods.IsNow(SkyMoods.All.First(mood => mood.Name == "Day"), new EnvironmentData()));

        [Test]
        public void EveryMoodCanBeSetByHand()
        {
            foreach (SkyMoods.Mood mood in SkyMoods.All)
            {
                Assert.LessOrEqual(mood.Look.fogStart, mood.Look.fogEnd, mood.Name);
                Assert.That(mood.Look.sunIntensity, Is.InRange(0f, 3f), mood.Name);
            }
        }
    }
}
