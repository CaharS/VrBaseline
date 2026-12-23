using NUnit.Framework;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class ViewZoomTests
    {
        [Test]
        public void PanelsStayReadableAndBuildingKeepsTrueSizes()
        {
            Assert.AreEqual(4f, ViewZoom.Wanted(4f, false, false));
            Assert.AreEqual(0.4f, ViewZoom.Wanted(0.4f, false, false));
            Assert.That(ViewZoom.Wanted(4f, true, false), Is.InRange(1.1f, 2f));
            Assert.That(ViewZoom.Wanted(0.4f, true, true), Is.InRange(0.5f, 0.9f), "shows what the setting does while building too");
            Assert.AreEqual(1f, ViewZoom.Wanted(1f, true, false));
            Assert.AreEqual(1f, ViewZoom.Wanted(4f, false, true));
        }
    }
}
