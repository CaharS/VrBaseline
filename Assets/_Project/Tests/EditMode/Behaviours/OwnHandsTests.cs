using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Tests.Behaviours
{
    public class OwnHandsTests
    {
        [Test]
        public void OneHandHoldsItAsItIsTurned()
        {
            var hand = new Pose(Vector3.up, Quaternion.Euler(10f, 20f, 30f));
            Assert.AreEqual(hand, OwnHands.Between(hand, null));
        }

        [Test]
        public void BothHandsHoldItFromTheFirstToTheSecond()
        {
            var first = new Pose(new Vector3(0.1f, 1f, 0f), Quaternion.Euler(0f, 0f, 20f));
            Pose hands = OwnHands.Between(first, new Pose(new Vector3(0.1f, 1f, 0.4f), Quaternion.identity));

            Assert.AreEqual(first.position, hands.position);
            Assert.Less(Vector3.Angle(Vector3.forward, hands.rotation * Vector3.forward), 0.01f);
            Assert.Less(Vector3.Angle(first.rotation * Vector3.up, hands.rotation * Vector3.up), 0.01f, "it rolls with the first hand");
        }

        [Test]
        public void HandsInTheSamePlaceAreNoProblem()
        {
            var hand = new Pose(Vector3.up, Quaternion.identity);
            Assert.AreEqual(hand, OwnHands.Between(hand, hand));
        }
    }
}
