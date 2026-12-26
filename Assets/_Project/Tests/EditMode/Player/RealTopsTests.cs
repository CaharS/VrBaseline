using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class RealTopsTests
    {
        Scene _scene;

        [SetUp]
        public void SetUp() => _scene = EditorSceneManager.NewPreviewScene();

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        GameObject Cube(Vector3 position, int layer)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(cube, _scene);
            cube.transform.position = position;
            cube.layer = layer;
            return cube;
        }

        // The whole idea rests on this rule of the physics engine.
        [Test]
        public void OnlyWhatIsPutDownMeetsARealTop()
        {
            Cube(Vector3.zero, PlayerRig.RealThingsLayer).AddComponent<Rigidbody>().isKinematic = true;
            var other = Cube(new Vector3(-0.3f, 1.2f, 0f), 0).AddComponent<Rigidbody>();
            var putDown = Cube(new Vector3(0.3f, 3f, 0f), 0).AddComponent<Rigidbody>();
            putDown.includeLayers |= 1 << PlayerRig.RealThingsLayer;

            for (int i = 0; i < 144; i++)
                _scene.GetPhysicsScene().Simulate(1f / 72f);

            Assert.AreEqual(1f, putDown.position.y, 0.05f, "lies on it");
            Assert.Less(other.position.y, -3f, "falls through");
        }

        // And this one, for a player who wants everything to bump into their things.
        [Test]
        public void AnObstacleMeetsTheWorldButNotThePlayer()
        {
            Cube(Vector3.zero, PlayerRig.RealThingsLayer).GetComponent<Collider>().includeLayers = ~PlayerRig.LayerMask;
            var loose = Cube(new Vector3(-0.3f, 1.2f, 0f), 0).AddComponent<Rigidbody>();
            var hand = Cube(new Vector3(0.3f, 3f, 0f), PlayerRig.Layer).AddComponent<Rigidbody>();

            for (int i = 0; i < 144; i++)
                _scene.GetPhysicsScene().Simulate(1f / 72f);

            Assert.AreEqual(1f, loose.position.y, 0.05f, "lies on it");
            Assert.Less(hand.position.y, -3f, "falls through");
        }

        [Test]
        public void TheWorldNeverAsksForThem() =>
            Assert.AreEqual(1 << PlayerRig.Layer | 1 << PlayerRig.RealThingsLayer, PlayerRig.LayerMask);
    }
}
