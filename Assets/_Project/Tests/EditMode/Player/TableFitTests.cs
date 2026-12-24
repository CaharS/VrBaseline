using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class TableFitTests
    {
        const float EyeHeight = 1.2f;

        class Limits : ITable
        {
            public float UpLimit { get; set; } = 0.2f;
            public float AheadLimit { get; set; } = 0.3f;
            public Pose EdgeFor(Vector3 eyes) => Pose.identity;
        }

        static Pose Edge(float up, float ahead, float turn = 0f, float aside = 0f) => new Pose(new Vector3(aside, up, ahead), Quaternion.Euler(0f, turn, 0f));

        // The table that far below and ahead of the eyes, somewhere in a room that is turned.
        static RealRoom Room(float below, float ahead, float aside = 0f, float turn = 0f)
        {
            Quaternion room = Quaternion.Euler(0f, 130f, 0f);
            var eyes = new Vector3(2f, 1.15f, -1f);
            return new RealRoom
            {
                seat = new RealSeat { eyes = eyes, turn = 130f },
                table = new RealTable { front = eyes + room * new Vector3(aside, -below, ahead), turn = 130f + turn, width = 1.4f, depth = 0.7f },
            };
        }

        static Vector3 EyesOf(Pose seat) => seat.position + seat.rotation * new Vector3(0f, EyeHeight, 0f);

        [TestCase(0.75f, 0.3f, 0.45f, 0.3f)]
        [TestCase(0.75f, 0.3f, 0.38f, 0.15f)]
        [TestCase(0.66f, 0.1f, 0.5f, 0.35f)]
        public void TheSeatMovesUntilTheTablesAreTheSame(float height, float ahead, float realBelow, float realAhead)
        {
            Assert.IsTrue(TableFit.TryFind(Edge(height, ahead), EyeHeight, new Limits(), Room(realBelow, realAhead), out Pose seat, out bool fits));
            Assert.IsTrue(fits);
            Vector3 toEdge = new Vector3(0f, height, ahead) - EyesOf(seat);
            Assert.AreEqual(-realBelow, toEdge.y, 0.001f);
            Assert.AreEqual(realAhead, toEdge.z, 0.001f);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, seat.rotation), 0.05f);
        }

        // The wheel stays in front of whoever sits near one end of their table.
        [Test]
        public void ItNeverMovesToASide()
        {
            Assert.IsTrue(TableFit.TryFind(Edge(0.75f, 0.3f), EyeHeight, new Limits(), Room(0.4f, 0.2f, 0.5f), out Pose seat, out _));
            Assert.AreEqual(0f, seat.position.x, 0.001f);
        }

        [Test]
        public void WhoeverSitsAtAnAngleToTheirTableSitsAtThatAngleHere()
        {
            Assert.IsTrue(TableFit.TryFind(Edge(0.75f, 0.3f, 10f), EyeHeight, new Limits(), Room(0.45f, 0.3f, 0f, 30f), out Pose seat, out bool fits));
            Assert.IsTrue(fits);
            Assert.AreEqual(-20f, Mathf.DeltaAngle(0f, seat.rotation.eulerAngles.y), 0.1f);
        }

        [Test]
        public void ItStopsAtTheLimitsAndSaysSo()
        {
            Assert.IsTrue(TableFit.TryFind(Edge(0.75f, 0.3f), EyeHeight, new Limits { UpLimit = 0.05f }, Room(0.7f, 0.3f), out Pose seat, out bool fits));
            Assert.IsFalse(fits);
            Assert.AreEqual(0.05f, seat.position.y, 0.001f);
        }

        [Test]
        public void ATableThatIsNotInFrontOfThePlayerMovesNothing()
        {
            Assert.IsFalse(TableFit.TryFind(Edge(0.75f, 0.3f), EyeHeight, new Limits(), Room(0.45f, 0.3f, 1.2f), out _, out _), "beside the table");
            Assert.IsFalse(TableFit.TryFind(Edge(0.75f, 0.3f), EyeHeight, new Limits(), Room(0.45f, 1.8f), out _, out _), "far from it");
            Assert.IsFalse(TableFit.TryFind(Edge(0.75f, 0.3f), EyeHeight, new Limits(), Room(0.45f, 0.3f, 0f, 90f), out _, out _), "turned away from it");
            Assert.IsFalse(TableFit.TryFind(Edge(0.75f, 0.3f), EyeHeight, new Limits(), new RealRoom(), out _, out _), "nothing measured");
        }

        [Test]
        public void OnlyTheTableSomebodySitsAtCounts()
        {
            Assert.Less(TableFit.Distance(Edge(0.75f, 0.3f), EyeHeight), 0.31f);
            Assert.AreEqual(Mathf.Infinity, TableFit.Distance(Edge(0.75f, 1.5f), EyeHeight), "across the room");
            Assert.AreEqual(Mathf.Infinity, TableFit.Distance(Edge(0.75f, 0.1f, 90f, 0.6f), EyeHeight), "at the side");
            Assert.AreEqual(Mathf.Infinity, TableFit.Distance(Edge(1.6f, 0.3f), EyeHeight), "a shelf");
        }
    }
}
