using UnityEngine;

namespace VrBaseline.Authoring
{
    // Counts the way a hand moves as steps of a value: sideways, up and down like a slider, or by turning the wrist
    // like a knob. Whichever it does first is the one that counts until it lets go. A slow hand counts tenths of
    // a step, a fast one goes through several at once.
    public sealed class HandTurn
    {
        enum Way
        {
            None,
            Sideways,
            Up,
            Twist,
        }

        // A hand moves this much just by pressing the trigger.
        const float Slack = 0.025f;
        const float TwistSlack = 10f;
        const float MetresPerDegree = 0.0015f;
        const float MetresPerStep = 0.015f;
        const float UsualSpeed = 0.2f;
        const float Slowest = 0.2f;
        const float SlowestWhole = 0.7f;
        const float Fastest = 2.5f;
        const float Smoothing = 0.06f;

        Way _way;
        Pose _start;
        Vector3 _right;
        Vector3 _up;
        float _reach;
        Quaternion _last;
        float _twist;
        float _at;
        float _speed;
        float _pace;
        float _steps;

        public bool IsTurning => _way != Way.None;
        // Without them it only ever counts whole steps.
        public bool HasTenths { get; set; }

        // Right and up are those of the panel, which is this far ahead of the hand. All in the space the hand is tracked in.
        public void Begin(Pose hand, float reach, Vector3 right, Vector3 up)
        {
            _way = Way.None;
            _start = hand;
            _reach = reach;
            _right = right;
            _up = up;
            _last = hand.rotation;
            _twist = 0f;
            _speed = 0f;
            _pace = 0f;
            _steps = 0f;
        }

        public void Move(Pose hand, float deltaTime)
        {
            _twist += Twist(_last, hand.rotation);
            _last = hand.rotation;
            // Where it points counts, so moving the hand and only bending the wrist are the same.
            Vector3 moved = PointOf(hand) - PointOf(_start);
            if (_way == Way.None)
            {
                _way = Decide(hand, moved);
                _at = Along(moved);
                return;
            }
            float at = Along(moved);
            float travel = at - _at;
            _at = at;
            if (deltaTime <= 0f)
                return;
            _speed = Mathf.Lerp(_speed, Mathf.Abs(travel) / deltaTime, 1f - Mathf.Exp(-deltaTime / Smoothing));
            _pace = Mathf.Clamp(_speed / UsualSpeed, HasTenths ? Slowest : SlowestWhole, Fastest);
            _steps += travel / MetresPerStep * _pace;
        }

        // The steps since the last time, below 0 for back. What is left over counts the next time.
        public int Take(out bool tenths)
        {
            tenths = HasTenths && _pace < 1f;
            float size = tenths ? 0.1f : 1f;
            int count = (int)(_steps / size);
            _steps -= count * size;
            return count;
        }

        Way Decide(Pose hand, Vector3 moved)
        {
            float sideways = Mathf.Abs(Vector3.Dot(moved, _right)) / Slack;
            float up = Mathf.Abs(Vector3.Dot(moved, _up)) / Slack;
            float twist = Mathf.Abs(_twist) / TwistSlack;
            if (Mathf.Max(sideways, up, twist) < 1f)
                return Way.None;
            // A forearm is not quite where the hand points, so turning it swings the ray around as well.
            float rest = Vector3.Angle(_start.forward, hand.forward) / TwistSlack + Vector3.Distance(_start.position, hand.position) / Slack;
            return twist > rest ? Way.Twist : sideways > up ? Way.Sideways : Way.Up;
        }

        float Along(Vector3 moved) => _way == Way.Twist ? _twist * MetresPerDegree : Vector3.Dot(moved, _way == Way.Up ? _up : _right);

        Vector3 PointOf(Pose hand) => hand.position + hand.forward * _reach;

        // Around where the hand points, in degrees, clockwise as the player sees it.
        static float Twist(Quaternion from, Quaternion to)
        {
            Quaternion turn = to * Quaternion.Inverse(from);
            Vector3 forward = to * Vector3.forward;
            float half = Mathf.Atan2(turn.x * forward.x + turn.y * forward.y + turn.z * forward.z, turn.w);
            return -Mathf.DeltaAngle(0f, half * 2f * Mathf.Rad2Deg);
        }
    }
}
