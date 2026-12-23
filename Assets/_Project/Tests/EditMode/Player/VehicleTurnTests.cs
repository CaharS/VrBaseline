using NUnit.Framework;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class VehicleTurnTests
    {
        const float Frame = 1f / 72f;
        const float Step = 45f;

        VehicleTurn _turn;
        float _vehicle;
        float _view;
        float _furthest;
        int _steps;

        [SetUp]
        public void SetUp()
        {
            _turn = default;
            _vehicle = _view = _furthest = 0f;
            _steps = 0;
        }

        void Drive(TurnMode mode, float degreesPerSecond, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                float turned = degreesPerSecond * Frame;
                _vehicle += turned;
                float follow = _turn.Follow(mode, Step, turned, Frame);
                _view += follow;
                if (follow != 0f)
                    _steps++;
                _furthest = Mathf.Max(_furthest, Mathf.Abs(_vehicle - _view));
            }
        }

        [Test]
        public void SmoothTurnsAlongAtOnce()
        {
            Drive(TurnMode.Smooth, -120f, 2f);
            Assert.AreEqual(0f, _furthest, 1e-3f);
        }

        [Test]
        public void SnapFollowsInStepsAndLooksStraightAheadAfterTheCorner()
        {
            Drive(TurnMode.Snap, 90f, 2f);
            Assert.AreEqual(4, _steps);
            Assert.LessOrEqual(_furthest, Step * 0.5f + 2f);

            Drive(TurnMode.Snap, 0f, 1f);
            Assert.AreEqual(_vehicle, _view, 2f, "less than that is not worth a jolt");
        }

        [Test]
        public void OffLeavesTurningToThePlayer()
        {
            Drive(TurnMode.Off, 90f, 2f);
            Assert.AreEqual(0f, _view);

            Drive(TurnMode.Smooth, 0f, 0.1f);
            Assert.AreEqual(0f, _view, "switched on later, it does not catch up all at once");
        }
    }
}
