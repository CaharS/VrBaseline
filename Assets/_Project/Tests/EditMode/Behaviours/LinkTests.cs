using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class LinkTests
    {
        class Probe : MonoBehaviour, IPortProvider
        {
            public readonly ValuePort ValueOut = new ValuePort();
            public readonly EventPort EventOut = new EventPort();
            public float Value;
            public int Events;

            public void CollectPorts(PortMap ports)
            {
                ports.Output("value", ValueOut);
                ports.Output("event", EventOut);
                ports.Input("setValue", v => Value = v);
                ports.Input("fire", (EventSignal signal) => Events++);
            }
        }

        GameObject _object;
        Probe _probe;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Probe");
            _probe = _object.AddComponent<Probe>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_object);

        LinkConnection Connect(string output, string input, float scale = 1f, float offset = 0f)
        {
            LinkConnection link = LinkConnection.Create(_probe, output, _probe, input, scale, offset, out string error);
            Assert.IsNull(error);
            link.Connect();
            return link;
        }

        [Test]
        public void ValueArrivesScaledAndAtOnce()
        {
            _probe.ValueOut.Set(1f);
            LinkConnection link = Connect("value", "setValue", 0.5f, 0.25f);
            Assert.AreEqual(0.75f, _probe.Value);

            link.Disconnect();
            _probe.ValueOut.Set(0f);
            Assert.AreEqual(0.75f, _probe.Value);
        }

        [Test]
        public void ValueFiresAnEventOncePerRise()
        {
            Connect("value", "fire");
            foreach (float value in new[] { 0.4f, 0.6f, 0.9f, 0.1f, 1f })
                _probe.ValueOut.Set(value);
            Assert.AreEqual(2, _probe.Events);
        }

        [Test]
        public void PortsThatDoNotFitAreExplained()
        {
            Assert.IsNull(LinkConnection.Create(_probe, "event", _probe, "setValue", 1f, 0f, out string error));
            StringAssert.Contains("cannot drive", error);
            Assert.IsNull(LinkConnection.Create(_probe, "nope", _probe, "fire", 1f, 0f, out error));
            StringAssert.Contains("no output 'nope'", error);
        }

        [TestCase(-90f, -90f, 45f, -1f)]
        [TestCase(45f, -90f, 45f, 1f)]
        [TestCase(0f, -90f, 45f, 0f)]
        [TestCase(0.1f, 0f, 0.4f, 0.25f)]
        public void MechanismValueKeepsZeroAtZero(float position, float min, float max, float expected)
        {
            Assert.AreEqual(expected, Mechanism.Normalize(position, min, max), 1e-5f);
            Assert.AreEqual(position, Mechanism.Denormalize(expected, min, max), 1e-4f);
        }
    }
}
