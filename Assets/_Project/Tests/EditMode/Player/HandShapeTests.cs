using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class HandShapeTests
    {
        static BodyPoints Hand(float side)
        {
            var points = new BodyPoints();
            HandShape.Add(points, 0, side);
            return points;
        }

        [Test]
        public void TheRightHandIsTheLeftOneInAMirror()
        {
            BodyPoints left = Hand(-1f);
            BodyPoints right = Hand(1f);
            Assert.AreEqual(left.Count, right.Count);
            var mirror = new Vector3(-1f, 1f, 1f);
            for (int i = 0; i < left.Count; i++)
            {
                Assert.Less(Vector3.Distance(Vector3.Scale(left.Positions[i], mirror), right.Positions[i]), 1e-6f);
                Assert.Less(Vector3.Distance(Vector3.Scale(left.Normals[i], mirror), right.Normals[i]), 1e-6f);
            }
        }

        // Whoever changes the shape has to move the buttons in the rig along with it.
        [TestCase("_trigger")]
        [TestCase("_grip")]
        [TestCase("_stick")]
        [TestCase("_primary")]
        [TestCase("_secondary")]
        [TestCase("_menu")]
        public void EveryButtonOfTheRigSticksOutOfTheHand(string button)
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Rig/PlayerRig.prefab");
            ControllerVisual[] visuals = rig.GetComponentsInChildren<ControllerVisual>(true);
            Assert.AreEqual(2, visuals.Length);
            foreach (ControllerVisual visual in visuals)
            {
                var data = new SerializedObject(visual);
                var part = (Transform)data.FindProperty(button).objectReferenceValue;
                var hand = (MeshFilter)data.FindProperty("_hand").objectReferenceValue;
                Matrix4x4 toHand = hand.transform.worldToLocalMatrix * part.localToWorldMatrix;
                float[] reach = part.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => HandShape.Reach(toHand.MultiplyPoint3x4(v))).ToArray();
                Assert.Greater(reach.Max(), 1.01f, visual.transform.parent.name + ": it is buried");
                Assert.Less(reach.Min(), 1f, visual.transform.parent.name + ": it floats");
            }
        }
    }
}
