using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class TablePlaceTests
    {
        GameObject _table;
        TablePlace _place;

        [SetUp]
        public void SetUp()
        {
            _table = new GameObject("Table");
            _table.transform.SetPositionAndRotation(new Vector3(3f, 0.7f, 1f), Quaternion.Euler(0f, 90f, 0f));
            GameObject shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shape.transform.SetParent(_table.transform, false);
            shape.transform.localScale = new Vector3(1.2f, 0.1f, 0.6f);
            _place = _table.AddComponent<TablePlace>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_table);

        // Where somebody sits, seen from the table, and the edge in front of them.
        [TestCase(0.2f, -0.6f, 0.2f, -0.3f, 0f)]
        [TestCase(-0.3f, 0.7f, -0.3f, 0.3f, 180f)]
        [TestCase(1f, 0.1f, 0.6f, 0.1f, -90f)]
        [TestCase(-1f, 0f, -0.6f, 0f, 90f)]
        [TestCase(0.1f, -0.25f, 0.1f, -0.3f, 0f)]
        public void AnySideCanBeSatAt(float x, float z, float edgeX, float edgeZ, float turn)
        {
            Pose edge = _place.EdgeFor(_table.transform.TransformPoint(x, 0.5f, z));
            Assert.Less(Vector3.Distance(new Vector3(edgeX, 0.05f, edgeZ), _table.transform.InverseTransformPoint(edge.position)), 0.001f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(90f + turn, edge.rotation.eulerAngles.y), 0.1f);
        }
    }
}
