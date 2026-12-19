using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class ResourceTests
    {
        GameObject _device;
        Resource _resource;
        Consumer _consumer;
        int _used;
        int _failed;

        [SetUp]
        public void SetUp()
        {
            _device = new GameObject("Device");
            _resource = _device.AddComponent<Resource>();
            _resource.Configure(new ResourceSettings { kind = "ammo", amount = 2f, max = 5f });
            _consumer = _device.AddComponent<Consumer>();
            _consumer.Configure(new ConsumerSettings { kind = "Ammo", perUse = 1f });
            _used = _failed = 0;
            PortMap ports = PortMap.Of(_consumer);
            ports.EventOutputs["used"].Raised += _ => _used++;
            ports.EventOutputs["failed"].Raised += _ => _failed++;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_device);

        [Test]
        public void UsingSpendsUntilNothingIsLeft()
        {
            for (int i = 0; i < 3; i++)
                _consumer.Use(default);

            Assert.AreEqual(2, _used);
            Assert.AreEqual(1, _failed);
            Assert.AreEqual(0f, _resource.Amount);
        }

        [Test]
        public void TooLittleIsNotSpent()
        {
            Assert.IsFalse(_resource.TryTake(3f));
            Assert.AreEqual(2f, _resource.Amount);
        }

        [Test]
        public void AmountStaysInRangeAndReportsFilled()
        {
            int filled = 0;
            PortMap.Of(_resource).EventOutputs["filled"].Raised += _ => filled++;

            Assert.AreEqual(3f, _resource.Change(10f));
            Assert.AreEqual(5f, _resource.Amount);
            Assert.AreEqual(1f, _resource.Fraction);
            Assert.AreEqual(1, filled);
        }

        [Test]
        public void AnotherKindDoesNotWork()
        {
            _consumer.Configure(new ConsumerSettings { kind = "battery", perUse = 1f });
            _consumer.Use(default);
            Assert.AreEqual(1, _failed);
        }
    }
}
