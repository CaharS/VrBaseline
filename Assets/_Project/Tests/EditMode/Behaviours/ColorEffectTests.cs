using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Effects;

namespace VrBaseline.Tests.Behaviours
{
    public class ColorEffectTests
    {
        [Test]
        public void ColourFollowsTheValue()
        {
            var settings = new ColorSettings { low = Color.red, middle = Color.yellow, high = Color.green };

            Assert.AreEqual(Color.red, ColorEffect.Evaluate(settings, 0f));
            Assert.AreEqual(Color.yellow, ColorEffect.Evaluate(settings, 0.5f));
            Assert.AreEqual(Color.green, ColorEffect.Evaluate(settings, 1f));
            Assert.AreEqual(Color.Lerp(Color.red, Color.yellow, 0.5f), ColorEffect.Evaluate(settings, 0.25f));
        }
    }
}
