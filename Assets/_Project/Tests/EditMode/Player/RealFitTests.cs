using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class RealFitTests
    {
        // The real room, somewhere in an experience and turned.
        static readonly Pose Room = new Pose(new Vector3(10f, 2f, -4f), Quaternion.Euler(0f, 40f, 0f));
        static readonly Vector3 PoleSize = new Vector3(0.04f, 2.2f, 0.04f);

        static RealThing Thing(RealThingKind kind, Vector3 position, Vector3 size, Vector3 rotation = default) =>
            new RealThing { kind = kind, position = position, size = size, rotation = rotation };

        static RealThing Pole() => Thing(RealThingKind.Pole, new Vector3(0.7f, 1f, 0.3f), new Vector3(0.05f, 2f, 0.05f));

        static Vector3 In(Pose room, Vector3 position) => room.position + room.rotation * position;

        static void AreClose(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 0.002f, $"expected {expected:F3}, was {actual:F3}");

        static float Yaw(Pose from, Pose to) => Mathf.DeltaAngle(from.rotation.eulerAngles.y, to.rotation.eulerAngles.y);

        [Test]
        public void ThePoleComesToTheHandWithoutTurningTheWorld()
        {
            var place = new Pose(new Vector3(11f, 3.1f, -5f), Quaternion.Euler(0f, 77f, 0f));
            Assert.IsTrue(RealFit.TryFind(Pole(), place, PoleSize, Room, In(Room, new Vector3(0f, 1.6f, 0f)), false, out Pose room, out float moved));
            Vector3 there = In(room, Pole().position);
            AreClose(new Vector3(11f, there.y, -5f), there);
            Assert.AreEqual(2f, room.position.y, 0.001f, "the floor stays where it is");
            Assert.AreEqual(0f, Yaw(Room, room), 0.01f);
            Assert.AreEqual(Vector3.ProjectOnPlane(room.position - Room.position, Vector3.up).magnitude, moved, 0.001f);
        }

        [Test]
        public void AtTheStartThePlayerStandsOnTheSameSideOfThePole()
        {
            var eyesInRoom = new Vector3(0f, 1.6f, 0f);
            Vector3 eyes = In(Room, eyesInRoom);
            // In the aisle, 0.8 m behind the pole.
            var place = new Pose(new Vector3(eyes.x, 3.1f, eyes.z + 0.8f), Quaternion.identity);
            Assert.IsTrue(RealFit.TryFind(Pole(), place, PoleSize, Room, eyes, true, out Pose room, out float moved));
            Vector3 now = In(room, eyesInRoom);
            Assert.AreEqual(eyes.x, now.x, 0.002f, "still in the aisle");
            Assert.AreEqual(place.position.z - new Vector2(0.7f, 0.3f).magnitude, now.z, 0.002f, "as far away as in the real room");
            Assert.AreEqual(Mathf.Abs(now.z - eyes.z), moved, 0.002f);
        }

        [Test]
        public void AlongAWallThePlayerStaysWhereTheyAre()
        {
            RealThing wall = Thing(RealThingKind.Wall, new Vector3(0f, 1.2f, 1.35f), new Vector3(2f, 2.4f, 0.1f));
            var eyesInRoom = new Vector3(0.4f, 1.6f, 0f);
            Vector3 eyes = In(Room, eyesInRoom);
            // Ten metres long, thicker, and it looks along x.
            var place = new Pose(new Vector3(eyes.x + 1.7f, 3f, eyes.z + 2f), Quaternion.Euler(0f, 90f, 0f));
            Assert.IsTrue(RealFit.TryFind(wall, place, new Vector3(10f, 3f, 0.3f), Room, eyes, true, out Pose room, out float moved));
            Vector3 now = In(room, eyesInRoom);
            Assert.AreEqual(eyes.z, now.z, 0.002f);
            Assert.AreEqual(place.position.x - 0.15f - 1.3f, now.x, 0.002f, "1.3 m from the front of the real one");
            Assert.AreEqual(50f, Yaw(Room, room), 0.01f);
            Assert.AreEqual(Mathf.Abs(now.x - eyes.x), moved, 0.002f);
        }

        [Test]
        public void ARailHasNoBeginningAndNoEnd()
        {
            RealThing rail = Thing(RealThingKind.Pole, new Vector3(0f, 1f, 0.6f), new Vector3(0.04f, 1.5f, 0.04f), new Vector3(0f, 0f, 90f));
            var place = new Pose(In(Room, new Vector3(0f, 1.05f, 0.7f)), Room.rotation * Quaternion.Euler(0f, 0f, -90f));
            Assert.IsTrue(RealFit.TryFind(rail, place, PoleSize, Room, In(Room, new Vector3(0f, 1.6f, 0f)), true, out Pose room, out float moved));
            Assert.AreEqual(0f, Yaw(Room, room), 0.01f);
            Assert.AreEqual(0.1f, moved, 0.002f);
            place.position.y += 0.3f;
            Assert.IsFalse(RealFit.TryFind(rail, place, PoleSize, Room, Room.position, true, out _, out _), "too high");
        }

        [Test]
        public void OnlyWhatIsAlikeFits()
        {
            var place = new Pose(In(Room, new Vector3(0f, 0.1f, 1f)), Room.rotation);
            Assert.IsFalse(RealFit.TryFind(Pole(), new Pose(place.position, Quaternion.Euler(90f, 0f, 0f)), PoleSize, Room, Room.position, true, out _, out _), "one stands, one lies");
            RealThing step = Thing(RealThingKind.Box, new Vector3(0f, 0.1f, 0.9f), new Vector3(0.7f, 0.2f, 0.3f));
            Assert.IsTrue(RealFit.TryFind(step, place, new Vector3(1f, 0.2f, 0.5f), Room, Room.position, true, out Pose room, out _));
            AreClose(place.position + place.rotation * new Vector3(0f, 0f, -0.25f), In(room, new Vector3(0f, 0.1f, 0.75f)));
            Assert.IsFalse(RealFit.TryFind(step, place, new Vector3(1f, 0.6f, 0.5f), Room, Room.position, true, out _, out _), "20 cm lower");
        }
    }
}
