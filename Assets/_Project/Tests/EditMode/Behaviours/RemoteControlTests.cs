using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;

namespace VrBaseline.Tests.Behaviours
{
    public class RemoteControlTests
    {
        readonly List<GameObject> _objects = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _objects)
            {
                if (made.TryGetComponent(out RemoteControl remote))
                    Call(remote, "OnDisable");
                if (made.TryGetComponent(out VehicleBody body))
                    Call(body, "OnDisable");
                Object.DestroyImmediate(made);
            }
            _objects.Clear();
        }

        // Edit mode wakes nothing up, so this does what the first frame would.
        static void Call(Component component, string message) =>
            component.GetType().GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(component, null);

        GameObject Make(string name, float x)
        {
            var made = new GameObject(name);
            made.transform.position = new Vector3(x, 0f, 0f);
            _objects.Add(made);
            return made;
        }

        VehicleBody Vehicle(string tag, float x)
        {
            GameObject made = Make(tag, x);
            made.AddComponent<ObjectTags>().SetTags(new[] { tag });
            made.AddComponent<Vehicle>();
            var body = made.AddComponent<VehicleBody>();
            body.Configure(new VehicleBodySettings { enterRadius = 1f });
            Call(made.GetComponent<Vehicle>(), "Awake");
            Call(body, "Awake");
            Call(body, "OnEnable");
            return body;
        }

        void Remote(string tag, float x)
        {
            GameObject made = Make("Remote", x);
            made.AddComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
            var remote = made.AddComponent<RemoteControl>();
            remote.Configure(new RemoteControlSettings { vehicleTag = tag });
            Call(remote, "Awake");
            Call(remote, "OnEnable");
            Call(remote, "Start");
        }

        [Test]
        public void ItBelongsToTheNearestVehicleOfItsKind()
        {
            VehicleBody car = Vehicle("car", 1f);
            VehicleBody near = Vehicle("drone", 3f);
            VehicleBody far = Vehicle("drone", 9f);
            Remote("drone", 0f);

            Assert.IsTrue(RemoteControl.IsFor(near));
            Assert.IsFalse(RemoteControl.IsFor(far));
            Assert.IsFalse(RemoteControl.IsFor(car));
            Assert.AreEqual(0f, near.EnterRadius, "only its remote starts it");
            Assert.AreEqual(1f, far.EnterRadius);
        }

        [TestCase(2f, 2f, 1f)]
        [TestCase(0.02f, 0.02f, 0f)]
        public void WithARemoteItStaysWhereItIsLeftAndRunsInTheAir(float height, float stays, float runs)
        {
            GameObject floor = Make("Floor", 0f);
            floor.AddComponent<BoxCollider>().center = new Vector3(0f, -0.5f, 0f);
            VehicleBody drone = Vehicle("drone", 0f);
            var ports = new PortMap();
            drone.CollectPorts(ports);
            Remote("drone", 0f);
            drone.SetOccupied(true);
            drone.transform.position = new Vector3(0f, height, 0f);
            Physics.SyncTransforms();
            drone.SetOccupied(false);

            Assert.AreEqual(stays, drone.transform.position.y, 1e-4f);
            Assert.AreEqual(runs, ports.ValueOutputs["running"].Value);
            Assert.AreEqual(0f, ports.ValueOutputs["occupied"].Value);
        }

        [Test]
        public void WithoutARemoteItGoesBackToItsStart()
        {
            VehicleBody drone = Vehicle("drone", 1f);
            drone.SetOccupied(true);
            drone.transform.position = new Vector3(5f, 2f, 0f);
            drone.SetOccupied(false);
            Assert.AreEqual(new Vector3(1f, 0f, 0f), drone.transform.position);
        }

        [Test]
        public void WithoutATagItTakesTheNearestOfAll()
        {
            VehicleBody car = Vehicle("car", 1f);
            Vehicle("drone", 3f);
            Remote("", 0f);
            Assert.IsTrue(RemoteControl.IsFor(car));
        }
    }
}
