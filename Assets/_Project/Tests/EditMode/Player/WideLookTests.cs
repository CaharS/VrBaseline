using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class WideLookTests
    {
        static Vector3 Look(ref WideLook look, Quaternion head, float zoom) => look.Further(head, zoom) * head * Vector3.forward;

        [Test]
        public void ThroughAWideLensTheViewTurnsFurtherThanTheHead()
        {
            var look = new WideLook();
            Vector3 aside = Look(ref look, Quaternion.Euler(0f, 30f, 0f), 0.5f);
            Assert.AreEqual(60f, Vector3.SignedAngle(Vector3.forward, aside, Vector3.up), 0.01f);

            Vector3 down = Look(ref look, Quaternion.Euler(20f, 0f, 0f), 0.5f);
            Assert.AreEqual(-40f, Mathf.Asin(down.y) * Mathf.Rad2Deg, 0.01f);
        }

        // A picture moves by the zoom times what the view turns.
        [TestCase(0.4f)]
        [TestCase(0.7f)]
        public void ThePictureMovesAsMuchAsTheHead(float zoom)
        {
            var look = new WideLook();
            Vector3 turned = Look(ref look, Quaternion.Euler(0f, 1f, 0f), zoom);
            Assert.AreEqual(1f, Vector3.Angle(Vector3.forward, turned) * zoom, 0.01f);
        }

        [TestCase(1f)]
        [TestCase(3f)]
        public void OtherwiseItLooksWhereTheHeadDoes(float zoom)
        {
            var look = new WideLook();
            Assert.AreEqual(Quaternion.identity, look.Further(Quaternion.Euler(20f, 100f, 5f), zoom));
        }

        [Test]
        public void TurningAllTheWayAroundNeverJumps()
        {
            var look = new WideLook();
            Vector3 last = Vector3.forward;
            float most = 0f;
            for (float turned = 0f; turned < 400f; turned += 2f)
            {
                Vector3 now = Look(ref look, Quaternion.Euler(0f, turned, 0f), 0.4f);
                most = Mathf.Max(most, Vector3.Angle(last, now));
                last = now;
            }
            Assert.AreEqual(5f, most, 0.01f);
        }

        [Test]
        public void TheHorizonStaysLevelAndLookingFarDownStopsThere()
        {
            var look = new WideLook();
            Quaternion head = Quaternion.Euler(60f, 40f, 0f);
            Quaternion view = look.Further(head, 0.4f) * head;
            Assert.AreEqual(0f, (view * Vector3.right).y, 1e-4f);
            Assert.Less((view * Vector3.forward).y, -0.99f);
            Assert.Greater((view * Vector3.up).y, 0f, "not over the top");
        }
    }
}
