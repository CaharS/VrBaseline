using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;

namespace VrBaseline.Tests.Authoring
{
    public class FreePlaceTests
    {
        // Away from the open scene.
        static readonly Vector3 s_Origin = new Vector3(0f, 5000f, 0f);
        static readonly Bounds s_Crate = new Bounds(new Vector3(0f, 0.2f, 0f), Vector3.one * 0.4f);

        readonly List<GameObject> _things = new List<GameObject>();
        Transform _eye;

        [SetUp]
        public void SetUp()
        {
            _eye = new GameObject("Eye").transform;
            _eye.position = s_Origin + Vector3.up * 1.6f;
            _things.Add(_eye.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject thing in _things)
                Object.DestroyImmediate(thing);
            _things.Clear();
        }

        void Block(Vector3 center, Vector3 size)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.transform.position = s_Origin + center;
            block.transform.localScale = size;
            _things.Add(block);
        }

        Vector3 Ahead(Quaternion rotation) => FreePlace.Ahead(_eye, null, s_Crate, rotation, 0.05f) - s_Origin;

        [Test]
        public void StandsOnTheFloorInFrontOfThePlayer()
        {
            Block(Vector3.down * 0.5f, new Vector3(20f, 1f, 20f));

            Vector3 place = Ahead(Quaternion.identity);

            Assert.AreEqual(0f, place.y, 0.002f);
            Assert.AreEqual(1f, place.z, 0.06f);
            Assert.AreEqual(0f, place.x, 0.002f);
        }

        [Test]
        public void StandsOnATableThatIsThere()
        {
            Block(Vector3.down * 0.5f, new Vector3(20f, 1f, 20f));
            Block(new Vector3(0f, 0.4f, 1f), new Vector3(1f, 0.8f, 1f));

            Assert.AreEqual(0.8f, Ahead(Quaternion.identity).y, 0.002f);
        }

        [Test]
        public void TheSecondOneGoesBesideTheFirst()
        {
            Block(Vector3.down * 0.5f, new Vector3(20f, 1f, 20f));
            Vector3 first = Ahead(Quaternion.identity);
            Block(first + Vector3.up * 0.2f, Vector3.one * 0.4f);

            Vector3 second = Ahead(Quaternion.identity);

            Assert.Greater(Mathf.Abs(second.x - first.x), 0.4f);
            Assert.AreEqual(0f, second.y, 0.002f);
        }

        [Test]
        public void FloatsWhereThereIsNoGround()
        {
            float y = Ahead(Quaternion.identity).y;
            Assert.Less(y, 1.6f);
            Assert.Greater(y, 0.5f);
        }

        [Test]
        public void CopiesStayClearOfTheOriginal()
        {
            var pose = new Pose(s_Origin, Quaternion.Euler(0f, 90f, 0f));
            var plank = new Bounds(Vector3.zero, new Vector3(0.4f, 0.1f, 2f));

            Vector3 offset = FreePlace.Beside(pose, plank, Vector3.right);

            Assert.AreEqual(2.05f, offset.x, 1e-3f);
            Assert.AreEqual(0f, offset.z, 1e-3f);
        }
    }
}
