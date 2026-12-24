using System;
using NUnit.Framework;
using VrBaseline.Behaviours.Sensors;
using VrBaseline.Player;

namespace VrBaseline.Tests.Behaviours
{
    public class RealThingSensorTests
    {
        [Test]
        public void EveryKindCanBeChosen()
        {
            Assert.IsNull(RealThingSensor.KindOf(RealThingChoice.Anything));
            Assert.AreEqual(RealThingKind.Pole, RealThingSensor.KindOf(RealThingChoice.Pole));
            Assert.AreEqual(RealThingKind.Box, RealThingSensor.KindOf(RealThingChoice.BoxOrStep));
            Assert.AreEqual(RealThingKind.Chair, RealThingSensor.KindOf(RealThingChoice.Chair));
            Assert.AreEqual(Enum.GetValues(typeof(RealThingKind)).Length + 1, Enum.GetValues(typeof(RealThingChoice)).Length);
        }
    }
}
