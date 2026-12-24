using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class RealThingTests
    {
        static readonly Vector3 Head = new Vector3(0f, 1.6f, 0f);

        static RealThing Read(RealThingKind kind, Vector3 first, Vector3 second, Vector3 third)
        {
            Assert.IsTrue(RealThing.TryRead(kind, first, second, third, Head, out RealThing thing));
            return thing;
        }

        static bool Fails(RealThingKind kind, Vector3 first, Vector3 second, Vector3 third) =>
            !RealThing.TryRead(kind, first, second, third, Head, out RealThing thing) && thing == null;

        static RealThing Step() => Read(RealThingKind.Box, new Vector3(-0.4f, 0.17f, 0.8f), new Vector3(0.4f, 0.17f, 0.8f), new Vector3(0.1f, 0.17f, 1.1f));

        static RealThing Wall() => Read(RealThingKind.Wall, new Vector3(-1f, 1.1f, 2f), new Vector3(1.4f, 0.8f, 2f), new Vector3(0.3f, 2.1f, 2.02f));

        static void AreClose(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 0.003f, $"expected {expected:F3}, was {actual:F3}");

        [Test]
        public void ThreeTouchesMakeAPole()
        {
            // Touched on the side of the player, 5 cm thick, a little crooked.
            RealThing pole = Read(RealThingKind.Pole, new Vector3(0.5f, 0.1f, 0.6f), new Vector3(0.51f, 1.9f, 0.6f), new Vector3(0.505f, 1f, 0.65f));
            AreClose(new Vector3(0.505f, 0.95f, 0.625f), pole.position);
            Assert.AreEqual(0.05f, pole.size.x, 0.002f);
            Assert.AreEqual(1.9f, pole.size.y, 0.002f, "down to the floor");
            AreClose(Vector3.up, pole.Rotation * Vector3.up);
        }

        [Test]
        public void APipeMayLieOrLean()
        {
            RealThing lying = Read(RealThingKind.Pole, new Vector3(-1f, 1f, 0.5f), new Vector3(0f, 1.02f, 1.5f), new Vector3(-0.5f, 1.05f, 1f));
            Vector3 along = lying.Rotation * Vector3.up;
            Assert.AreEqual(0f, along.y, 0.001f);
            Assert.AreEqual(1f, Mathf.Abs(Vector3.Dot(along, new Vector3(1f, 0f, 1f).normalized)), 0.001f);

            RealThing leaning = Read(RealThingKind.Pole, new Vector3(0f, 0.5f, 1f), new Vector3(1f, 1.5f, 1f), new Vector3(0.5f, 1f, 1.04f));
            Assert.AreEqual(45f, Vector3.Angle(leaning.Rotation * Vector3.up, Vector3.up), 0.5f);
        }

        [Test]
        public void ThreeTouchesMakeAWallBehindThem()
        {
            RealThing wall = Wall();
            Assert.AreEqual(2.4f, wall.size.x, 0.001f);
            Assert.AreEqual(2.1f, wall.size.y, 0.001f);
            AreClose(new Vector3(0.2f, 1.05f, 2f + wall.size.z * 0.5f), wall.position);
            Assert.AreEqual(0f, wall.Distance(new Vector3(0f, 1f, 2f)), 0.001f);
            Assert.AreEqual(0.5f, wall.Distance(new Vector3(0f, 1f, 1.5f)), 0.001f);

            RealThing sameWall = Read(RealThingKind.Wall, new Vector3(1.4f, 0.8f, 2f), new Vector3(-1f, 1.1f, 2f), new Vector3(0.3f, 2.1f, 2f));
            AreClose(wall.position, sameWall.position);
        }

        [Test]
        public void ThreeTouchesOnTopMakeAStep()
        {
            RealThing step = Step();
            AreClose(new Vector3(0f, 0.085f, 0.95f), step.position);
            AreClose(new Vector3(0.8f, 0.17f, 0.3f), step.size);
        }

        [Test]
        public void OtherTouchesDoNot()
        {
            Assert.IsTrue(Fails(RealThingKind.Pole, Vector3.up, Vector3.up * 1.1f, Vector3.up), "too short for a pole");
            Assert.IsTrue(Fails(RealThingKind.Pole, Vector3.up, Vector3.up * 2f, new Vector3(0.9f, 1.5f, 0f)), "one touch in the air");
            Assert.IsTrue(Fails(RealThingKind.Wall, new Vector3(-1f, 1f, 2f), new Vector3(1f, 1f, 2f), new Vector3(0f, 2f, 1.5f)), "in front of the wall");
            Assert.IsTrue(Fails(RealThingKind.Box, new Vector3(-0.4f, 0f, 1f), new Vector3(0.4f, 0f, 1f), new Vector3(0f, 0f, 1.4f)), "the floor");
        }

        [Test]
        public void EverythingMovesTogether()
        {
            var room = new RealRoom();
            RealThing wall = Wall();
            RealThing step = Step();
            room.things.Add(wall);
            room.things.Add(step);
            var moved = new Pose(new Vector3(0.7f, 0f, -1.1f), Quaternion.Euler(0f, 75f, 0f));
            Vector3 wallBefore = wall.position;

            // The step has corners, so it is asked for although the wall came first.
            Assert.IsTrue(room.TryGetEdge(out RealEdge edge, out RealThing of));
            Assert.AreSame(step, of);
            Assert.IsTrue(edge.TryFind(moved.position + moved.rotation * new Vector3(0.4f, 0.17f, 0.8f), moved.position + moved.rotation * new Vector3(-0.4f, 0.17f, 0.8f), moved.rotation, out Pose move));
            room.Move(move);
            AreClose(moved.position + moved.rotation * wallBefore, wall.position);
            Assert.AreEqual(0f, Quaternion.Angle(moved.rotation, wall.Rotation), 0.2f);
        }

        // Its ends are touched at any height.
        [Test]
        public void AWallNeverLiftsTheRoom()
        {
            Assert.IsTrue(Wall().TryGetEdge(out RealEdge edge));
            Assert.IsTrue(edge.TryFind(new Vector3(-0.8f, 0.4f, 2.3f), new Vector3(1.6f, 1.5f, 2.3f), Quaternion.identity, out Pose move));
            AreClose(new Vector3(0.2f, 0f, 0.3f), move.position);
        }

        [Test]
        public void OnlyPolesCannotBeFoundAgain()
        {
            var room = new RealRoom();
            room.things.Add(Read(RealThingKind.Pole, Vector3.up * 0.5f, Vector3.up * 1.9f, new Vector3(0.04f, 1f, 0f)));
            Assert.IsFalse(room.TryGetEdge(out _, out _));
            Assert.IsFalse(room.IsEmpty);
        }

        [Test]
        public void ThereIsOnlyAirUnderATable()
        {
            RealThing table = Read(RealThingKind.Table, new Vector3(-0.5f, 0.7f, 0.5f), new Vector3(0.5f, 0.7f, 0.5f), new Vector3(0f, 0.7f, 1.1f));
            Assert.AreEqual(0f, table.DistanceToTouch(new Vector3(0f, 0.7f, 0.8f)), 0.001f);
            Assert.AreEqual(0.05f, table.DistanceToTouch(new Vector3(0f, 0.75f, 0.8f)), 0.001f);
            Assert.AreEqual(0.35f, table.DistanceToTouch(new Vector3(0f, 0.3f, 0.8f)), 0.001f);
            Assert.AreEqual(0f, table.Distance(new Vector3(0f, 0.3f, 0.8f)), 0.001f, "but it still stands there");
        }

        [Test]
        public void OnlyALowBoxIsAStep()
        {
            Assert.IsTrue(Step().IsStep);
            Assert.IsFalse(Read(RealThingKind.Box, new Vector3(-0.4f, 0.6f, 0.8f), new Vector3(0.4f, 0.6f, 0.8f), new Vector3(0f, 0.6f, 1.1f)).IsStep, "too high");
            Assert.IsFalse(Read(RealThingKind.Chair, new Vector3(-0.2f, 0.4f, 0.8f), new Vector3(0.2f, 0.4f, 0.8f), new Vector3(0f, 0.4f, 1.2f)).IsStep, "not to stand on");
            Assert.IsFalse(Wall().HasTop);
        }

        [Test]
        public void SomethingIsOverATopThatIsTurned()
        {
            RealThing step = Step();
            step.Move(new Pose(new Vector3(1f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f)));
            // Its long side runs along z now, around (1.95, 0).
            Assert.IsTrue(step.IsOver(new Vector3(1.95f, 1f, 0.35f), 0f));
            Assert.IsFalse(step.IsOver(new Vector3(2.3f, 1f, 0f), 0f));
            Assert.IsTrue(step.IsOver(new Vector3(2.13f, 1f, 0f), 0.05f), "a little beside it");
        }
    }
}
