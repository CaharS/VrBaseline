using UnityEngine;

namespace VrBaseline.Player
{
    // How far the player turns by moving two gripping hands around each other. Measured in the rig's own space,
    // so turning with the stick at the same time does not count as moving the hands.
    public struct ClimbTurn
    {
        // Metres beside each other. Hands above each other, as on a ladder, say nothing about a direction.
        const float LeastSpread = 0.1f;
        // Degrees. Trembling and pulling oneself up must not swing the view.
        internal const float Slack = 3f;

        float _angle;
        bool _started;

        public void Reset() => _started = false;

        // from one hand to the other. Returns the degrees the rig has to turn now.
        public float Step(Vector3 between)
        {
            between.y = 0f;
            if (between.sqrMagnitude < LeastSpread * LeastSpread)
            {
                _started = false;
                return 0f;
            }
            float angle = Mathf.Atan2(between.x, between.z) * Mathf.Rad2Deg;
            if (!_started)
            {
                _started = true;
                _angle = angle;
                return 0f;
            }
            float moved = Mathf.DeltaAngle(_angle, angle);
            float turn = Mathf.Sign(moved) * Mathf.Max(0f, Mathf.Abs(moved) - Slack);
            _angle += turn;
            return -turn;
        }
    }
}
