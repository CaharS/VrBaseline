using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class VehicleBodyTests
    {
        GameObject _object;

        [SetUp]
        public void SetUp() => _object = new GameObject("Drone");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_object);

        [Test]
        public void TheEyesStayInsideTheRoomItTakes()
        {
            var settings = new VehicleBodySettings { eyeHeight = 0.16f, room = new Vector3(0.4f, 0.3f, 0.02f) };
            var body = _object.AddComponent<VehicleBody>();
            body.Configure(settings);
            var room = _object.GetComponent<BoxCollider>();

            Assert.IsFalse(room.isTrigger);
            Assert.AreEqual(settings.room, room.size);
            Assert.AreEqual(new Vector3(0f, 0.16f, 0f), room.center);
            Assert.Less(body.SlideLimit.x, 0.2f);
            Assert.Less(body.SlideLimit.y, 0.15f);
            Assert.AreEqual(0f, body.SlideLimit.z, "too thin to lean in");
        }

        [Test]
        public void ALargerVehicleHasALargerPlayer()
        {
            var settings = new VehicleBodySettings { playerSize = 0.25f, eyeHeight = 0.1f, room = Vector3.one, enterRadius = 1f };
            settings.Scale(2f);

            Assert.AreEqual(0.5f, settings.playerSize);
            Assert.AreEqual(0.2f, settings.eyeHeight);
            Assert.AreEqual(Vector3.one * 2f, settings.room);
            Assert.AreEqual(1f, settings.enterRadius, "it is no easier to reach");
        }
    }
}
