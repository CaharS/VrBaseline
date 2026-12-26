using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Sensors;

namespace VrBaseline.Tests.Behaviours
{
    public class SensorTests
    {
        [TestCase(0f, 5f, true)]
        [TestCase(40f, 5f, true)]
        [TestCase(50f, 5f, false)]
        [TestCase(0f, 11f, false)]
        public void EyesSeeWhatIsInFrontOfThem(float aside, float distance, bool expected)
        {
            Vector3 way = Quaternion.Euler(0f, aside, 0f) * Vector3.forward * distance;
            Assert.AreEqual(expected, EyesSensor.IsInView(way, Vector3.forward, 90f, 10f));
        }

        // A statue as tall as the player, three metres away.
        [TestCase(0f, 0f, true)]
        [TestCase(25f, 0f, true)]
        [TestCase(-3f, 0f, true)]
        [TestCase(-10f, 0f, false)]
        [TestCase(0f, 6f, true)]
        [TestCase(0f, 12f, false)]
        [TestCase(0f, 180f, false)]
        public void ThePlayerLooksAtAnyPartOfSomething(float down, float aside, bool expected)
        {
            var statue = new Bounds(new Vector3(0f, 0.8f, 3f), new Vector3(0.4f, 1.6f, 0.4f));
            var gaze = new Ray(new Vector3(0f, 1.6f, 0f), Quaternion.Euler(down, aside, 0f) * Vector3.forward);

            Assert.AreEqual(expected, GazeSensor.Meets(gaze, statue, 4f, out Vector3 at));
            Assert.LessOrEqual(statue.SqrDistance(at), 1e-6f);
        }

        [TestCase(65f, NumberStyle.Whole, "65")]
        [TestCase(12.34f, NumberStyle.Tenths, "12.3")]
        [TestCase(-0.5f, NumberStyle.Tenths, "-0.5")]
        [TestCase(65.9f, NumberStyle.Time, "1:05")]
        [TestCase(65.37f, NumberStyle.ExactTime, "1:05.3")]
        [TestCase(0f, NumberStyle.ExactTime, "0:00.0")]
        public void NumbersAreWrittenAsAsked(float value, NumberStyle style, string expected) =>
            Assert.AreEqual(expected, TextLabel.Write(TextLabel.InUnits(value, style), style));

        // A gate hides itself with the first part of a car, and the wheels still arrive in the same step.
        [Test]
        public void AHiddenAreaNoticesNothingAndIsReadyWhenItComesBack()
        {
            var gate = new GameObject("Gate");
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            try
            {
                var area = gate.AddComponent<AreaSensor>();
                int entered = 0;
                PortMap.Of(area).EventOutputs["entered"].Raised += _ => entered++;
                gate.SetActive(false);
                area.OnTriggerEnter(wheel.GetComponent<Collider>());
                Assert.AreEqual(0, entered);

                gate.SetActive(true);
                area.OnTriggerEnter(wheel.GetComponent<Collider>());
                Assert.AreEqual(1, entered);
            }
            finally
            {
                Object.DestroyImmediate(gate);
                Object.DestroyImmediate(wheel);
            }
        }

        [Test]
        public void EveryBehaviourCanSayWhatItsPortsAre()
        {
            foreach (BehaviourDefinition definition in BehaviourCatalog.All)
            {
                Assert.AreEqual(definition.Ports.Count, definition.Ports.Select(port => (port.Name, port.IsInput)).Distinct().Count(), definition.Id);
                foreach (PortInfo port in definition.Ports.Where(port => port.Label != null))
                    Assert.LessOrEqual(port.Label.Length, 40, $"{definition.Id}.{port.Name}");
            }
            Assert.IsNull(GameObject.Find("Ports"));
        }
    }
}
