using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class RealRoomTests
    {
        static readonly Vector3 Left = new Vector3(-0.6f, 0.74f, 0.5f);
        static readonly Vector3 Right = new Vector3(0.6f, 0.75f, 0.5f);
        static readonly Vector3 Back = new Vector3(0.3f, 0.73f, 1.1f);

        static RealTable Table()
        {
            Assert.IsTrue(RealTable.TryRead(Left, Right, Back, out RealTable table));
            return table;
        }

        static RealSeat Seat(float turn = 0f) => RealSeat.Of(new Vector3(0f, 1.2f, 0f), Quaternion.Euler(10f, turn, 3f), 1.6f);

        static void AreClose(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 0.002f, $"expected {expected:F3}, was {actual:F3}");

        [Test]
        public void ThreeTouchesMakeATable()
        {
            RealTable table = Table();
            AreClose(new Vector3(0f, 0.745f, 0.5f), table.front);
            Assert.AreEqual(1.2f, table.width, 0.001f);
            Assert.AreEqual(0.6f, table.depth, 0.001f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, table.turn), 0.01f);
        }

        [Test]
        public void CornersMayBeTouchedTheOtherWayRound()
        {
            Assert.IsTrue(RealTable.TryRead(Right, Left, Back, out RealTable table));
            Assert.AreEqual(0.6f, table.depth, 0.001f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, table.turn), 0.01f);
        }

        [Test]
        public void OtherTouchesDoNot()
        {
            Assert.IsFalse(RealTable.TryRead(Left, Left + new Vector3(0.05f, 0f, 0f), Back, out _), "twice the same corner");
            Assert.IsFalse(RealTable.TryRead(Left, Right, Right, out _), "no depth");
            Assert.IsFalse(RealTable.TryRead(Left, Right + Vector3.down * 0.3f, Back, out _), "one touch in the air");
            Assert.IsFalse(RealTable.TryRead(Left, Right, Back + Vector3.up * 0.3f, out _), "a shelf behind it");
        }

        [Test]
        public void TouchingTheCornersAgainFindsTheWholeRoom()
        {
            var room = new RealRoom();
            room.SetSeat(Seat());
            room.SetTable(Table());
            var moved = new Pose(new Vector3(1.3f, 0.02f, -0.7f), Quaternion.Euler(0f, 130f, 0f));
            Assert.IsTrue(room.table.Edge.TryFind(moved.position + moved.rotation * Left, moved.position + moved.rotation * Right, moved.rotation, out Pose move));
            room.Move(move);
            AreClose(moved.position + moved.rotation * new Vector3(0f, 1.2f, 0f), room.seat.eyes);
            AreClose(moved.position + moved.rotation * new Vector3(0f, 0.745f, 0.5f), room.table.front);
            Assert.AreEqual(0f, Mathf.DeltaAngle(130f, room.seat.turn), 0.1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(130f, room.table.turn), 0.1f);
        }

        [Test]
        public void AnotherTableIsNotTakenForTheSame() =>
            Assert.IsFalse(Table().Edge.TryFind(Left, Right + new Vector3(0.3f, 0f, 0f), Quaternion.identity, out _));

        // Looking down at the corner that is touched second.
        [TestCase(-50f)]
        [TestCase(0f)]
        [TestCase(50f)]
        public void TheOrderOfTheCornersDoesNotTurnTheRoomAround(float aside)
        {
            Quaternion look = Quaternion.Euler(60f, aside, 0f);
            Assert.IsTrue(Table().Edge.TryFind(Right, Left, look, out Pose move));
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, move.rotation), 0.1f);
            AreClose(Vector3.zero, move.position);
        }

        [Test]
        public void SittingUprightMakesASeat()
        {
            RealSeat seat = Seat(40f);
            Assert.AreEqual(40f, seat.turn, 1f);
            Assert.AreEqual(0.43f, seat.height, 0.02f);
            Assert.IsFalse(RealSeat.IsStanding(seat.eyes, 1.6f));
            Assert.IsTrue(RealSeat.IsStanding(new Vector3(0f, 1.58f, 0f), 1.6f));
        }

        [Test]
        public void WhoeverLeansStillSitsInIt()
        {
            RealSeat seat = Seat();
            Assert.IsTrue(seat.Holds(new Vector3(0.05f, 1.1f, 0.3f)), "leaning ahead");
            Assert.IsFalse(seat.Holds(new Vector3(0f, 1.6f, 0f)), "standing in front of it");
            Assert.IsFalse(seat.Holds(new Vector3(0.6f, 1.2f, 0f)), "sitting beside it");
        }

        [Test]
        public void ASeatInFrontOfTheTableFacesIt()
        {
            var room = new RealRoom();
            room.SetTable(Table());
            room.SetSeat(Seat(9f));
            Assert.AreEqual(room.table.turn, room.seat.turn, 0.01f);
            room.SetSeat(Seat(90f));
            Assert.AreEqual(90f, room.seat.turn, 1f);
        }
    }
}
