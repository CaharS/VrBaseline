using NUnit.Framework;
using UnityEngine;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class ViewEffectTests
    {
        [Test]
        public void OlderExperiencesSeeAsUsual()
        {
            ViewSettings view = ExperienceSettings.FromJson("{ \"player\": { \"zoom\": 2 } }").player.view;

            Assert.AreEqual(ViewEdges.None, view.edges);
            Assert.AreEqual(ViewFilter.None, view.filter);
            Assert.IsNotNull(ExperienceSettings.FromJson("{ \"player\": { \"view\": null } }").player.view);
        }

        [Test]
        public void HowItLooksIsKept()
        {
            var settings = new ExperienceSettings();
            settings.player.view = new ViewSettings { edges = ViewEdges.Toxic, edgeStrength = 0.3f, filter = ViewFilter.XRay, xrayTags = new[] { "key" } };

            ViewSettings read = settings.Copy().player.view;

            Assert.AreEqual(ViewEdges.Toxic, read.edges);
            Assert.AreEqual(0.3f, read.edgeStrength);
            Assert.AreEqual(ViewFilter.XRay, read.filter);
            CollectionAssert.AreEqual(new[] { "key" }, read.xrayTags);
        }

        [TestCase(new string[0], new[] { "key" }, true)]
        [TestCase(new string[0], new string[0], false)]
        [TestCase(new[] { "all" }, new[] { "key" }, true)]
        [TestCase(new[] { "Key" }, new[] { "key" }, true)]
        [TestCase(new[] { "door" }, new[] { "key" }, false)]
        public void XRayFindsWhatHasATag(string[] looksFor, string[] has, bool expected)
        {
            var thing = new GameObject("Thing");
            try
            {
                var tags = thing.AddComponent<ObjectTags>();
                tags.SetTags(has);
                Assert.AreEqual(expected, XRayView.Finds(looksFor, tags));
            }
            finally
            {
                Object.DestroyImmediate(thing);
            }
        }
    }
}
