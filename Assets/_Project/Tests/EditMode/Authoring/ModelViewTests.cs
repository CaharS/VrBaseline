using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;

namespace VrBaseline.Tests.Authoring
{
    public class ModelViewTests
    {
        static readonly Vector3 s_Head = new Vector3(0.2f, 1.6f, -0.1f);

        [Test]
        public void LandingLeadsBackToWhereThePlayerRose()
        {
            var focus = new Vector3(4f, 0f, 7f);
            Quaternion rig = Quaternion.Euler(0f, 30f, 0f);
            Vector3 look = rig * new Vector3(0f, -0.5f, 1f);

            Vector3 position = ModelView.RigPosition(focus, rig, s_Head, look, 10f);
            Vector3 head = position + rig * s_Head * 10f;

            Assert.Less(Vector3.Distance(focus, ModelView.Focus(head, look, 10f)), 1e-3f);
            Assert.AreEqual(7.5f, head.y, 1e-3f);
        }

        [Test]
        public void HandsStayOnThePointsTheyHold()
        {
            var rig = new Pose(new Vector3(1f, 0f, 2f), Quaternion.Euler(0f, 20f, 0f));
            float scale = 10f;
            var left = new Vector3(-0.2f, 1.2f, 0.4f);
            var right = new Vector3(0.2f, 1.2f, 0.5f);
            Vector3 held = World(rig, left, scale);
            Vector3 otherHeld = World(rig, right, scale);

            // The hands move apart and turn: the model grows, which makes the player smaller.
            left = new Vector3(-0.4f, 1.1f, 0.2f);
            right = new Vector3(0.3f, 1.1f, 0.7f);
            float before = scale;
            rig = ModelView.Hold(rig, World(rig, left, scale), World(rig, right, scale), held, otherHeld, ref scale);

            Assert.Less(scale, before);
            Assert.Less(Vector3.Distance(held, World(rig, left, scale)), 1e-3f);
            Assert.Less(Vector3.Distance(otherHeld, World(rig, right, scale)), 1e-3f);
        }

        [Test]
        public void SizeHasLimits()
        {
            float scale = 10f;
            ModelView.Hold(new Pose(Vector3.zero, Quaternion.identity), Vector3.zero, Vector3.right, Vector3.zero, Vector3.right * 900f, ref scale);
            Assert.AreEqual(ModelView.LargestScale, scale);
        }

        static Vector3 World(Pose rig, Vector3 hand, float scale) => rig.position + rig.rotation * hand * scale;
    }
}
