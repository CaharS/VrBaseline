using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Player;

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

        // Edit mode wakes nothing up, so this does what the first frame would.
        static void Wake(Component component) =>
            component.GetType().GetMethod("Awake", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(component, null);

        [TestCase(true, 1f)]
        [TestCase(false, 0f)]
        public void OnlyAFixedCameraLeansAndTheEyesStayWhereTheyAre(bool fixedCamera, float leans)
        {
            _object.AddComponent<Vehicle>();
            var body = _object.AddComponent<VehicleBody>();
            body.Configure(new VehicleBodySettings { eyeHeight = 0.16f, fixedCamera = fixedCamera, lean = 20f });
            Wake(_object.GetComponent<Vehicle>());
            Wake(body);
            body.Drive(new VehicleControls(new Vector2(1f, 0f), Vector2.zero, 0f, 0f));
            body.Follow(10f);

            Assert.AreEqual(20f * leans, Vector3.Angle(Vector3.up, body.Frame.up), 0.1f);
            Assert.GreaterOrEqual(Vector3.Dot(body.Frame.up, Vector3.right), 0f, "into the turn");
            Assert.Less((body.Frame.TransformPoint(0f, body.EyeHeight, 0f) - new Vector3(0f, 0.16f, 0f)).magnitude, 1e-5f);
            Assert.AreEqual(Vector3.up, _object.transform.up, "what it bumps into things with stays level");
        }

        [Test]
        public void BelowAGimbalOnlyTheFrameLeans()
        {
            Transform frame = new GameObject("frame").transform;
            frame.SetParent(_object.transform, false);
            _object.AddComponent<Vehicle>();
            var body = _object.AddComponent<VehicleBody>();
            body.Configure(new VehicleBodySettings { eyeHeight = 0.1f, fixedCamera = true, lean = 20f, gimbal = true });
            Wake(_object.GetComponent<Vehicle>());
            Wake(body);
            body.Drive(new VehicleControls(new Vector2(1f, 0f), Vector2.zero, 0f, 0f));
            body.Follow(10f);

            Assert.AreEqual(20f, Vector3.Angle(Vector3.up, frame.up), 0.1f);
            Assert.AreEqual(0f, Vector3.Angle(Vector3.up, body.Frame.up), 0.01f);
            Assert.Less((frame.TransformPoint(0f, 0.1f, 0f) - body.Frame.TransformPoint(0f, 0.1f, 0f)).magnitude, 1e-5f, "the frame leans around the camera");
        }

        [Test]
        public void TheGimbalFollowsATurnSoftly()
        {
            _object.AddComponent<Vehicle>();
            var body = _object.AddComponent<VehicleBody>();
            body.Configure(new VehicleBodySettings { gimbal = true });
            Wake(_object.GetComponent<Vehicle>());
            Wake(body);
            _object.transform.rotation = Quaternion.Euler(0f, 40f, 0f);
            body.Follow(0.05f);
            float soon = Mathf.DeltaAngle(0f, body.Frame.eulerAngles.y);
            body.Follow(10f);

            Assert.That(soon, Is.InRange(1f, 20f));
            Assert.AreEqual(40f, body.Frame.eulerAngles.y, 0.1f);
        }

        [Test]
        public void HoldingATriggerAimsTheCameraInsteadOfTheDrone()
        {
            _object.AddComponent<Vehicle>();
            var body = _object.AddComponent<VehicleBody>();
            body.Configure(new VehicleBodySettings { gimbal = true });
            Wake(_object.GetComponent<Vehicle>());
            Wake(body);
            body.Drive(new VehicleControls(Vector2.zero, new Vector2(0f, -1f), 1f, 0f));
            body.Follow(1f);
            Assert.Less(body.Frame.forward.y, -0.5f);
            Assert.AreEqual(Vector3.forward, _object.transform.forward);

            body.SetOccupied(false);
            Assert.AreEqual(0f, body.Frame.forward.y, 1e-4f, "the next one starts by looking ahead");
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
