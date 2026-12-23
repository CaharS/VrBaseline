using UnityEngine;

namespace VrBaseline.Authoring
{
    // An object being carried by one hand, or turned and resized between two. It keeps the exact pose; snapping
    // only changes what is shown and saved, so nothing gets lost between two steps of the grid.
    public sealed class ObjectDrag
    {
        const float ClosestAhead = 0.1f;
        // Two points held closer together than this only move the object: their direction says nothing.
        const float ClosestPoints = 0.05f;
        const float ClosestPerMetre = 0.03f;

        readonly Bounds _bounds;
        readonly float _startLowest;
        Pose _hand;
        Vector3 _point;
        Vector3 _otherPoint;

        // Bounds are along the object's own axes. Ahead is how far in front of the hand it is held, 0 when touched.
        public ObjectDrag(Pose start, Bounds bounds, Pose hand, float ahead)
        {
            Start = start;
            Exact = start;
            Factor = 1f;
            Ahead = ahead;
            _bounds = bounds;
            _hand = hand;
            _startLowest = Lowest(start.rotation, 1f);
        }

        public Pose Start { get; }
        public Pose Exact { get; private set; }
        public float Factor { get; private set; }
        public float Ahead { get; private set; }
        public float OtherAhead { get; private set; }

        Vector3 Centre => Exact.position + Exact.rotation * _bounds.center * Factor;

        // Reach moves it along the hand's direction, turn (degrees) around the upright through its middle.
        public void Follow(Pose hand, float reach, float turn, float viewScale)
        {
            Quaternion turned = hand.rotation * Quaternion.Inverse(_hand.rotation);
            Exact = new Pose(hand.position + turned * (Exact.position - _hand.position), (turned * Exact.rotation).normalized);
            _hand = hand;

            if (reach != 0f)
            {
                Vector3 ahead = hand.rotation * Vector3.forward;
                float distance = Vector3.Dot(Centre - hand.position, ahead);
                float closest = Mathf.Min(distance, ClosestAhead * viewScale);
                float moved = Mathf.Max(closest, distance + reach) - distance;
                Exact = new Pose(Exact.position + ahead * moved, Exact.rotation);
                Ahead = Mathf.Max(0f, Ahead + moved);
            }
            if (turn != 0f)
                Turn(Quaternion.AngleAxis(turn, Vector3.up), Centre, Centre, 1f);
        }

        // From now on each hand keeps the point it holds, as long as Exact is what is shown: steps in size and
        // angle would pull the object out of the hands. Goes on from the snapped pose, so nothing jumps.
        public void StartBoth(Pose hand, Pose otherHand, float otherAhead, float step, float longestSide)
        {
            Settle(step, longestSide);
            _hand = hand;
            OtherAhead = otherAhead;
            _point = Held(hand, Ahead);
            _otherPoint = Held(otherHand, OtherAhead);
        }

        public void FollowBoth(Pose hand, Pose otherHand, float viewScale, float longest)
        {
            Vector3 point = Held(hand, Ahead);
            Vector3 otherPoint = Held(otherHand, OtherAhead);
            Vector3 before = _otherPoint - _point;
            Vector3 now = otherPoint - point;
            float closest = Mathf.Max(ClosestPoints * viewScale, Mathf.Max(Ahead, OtherAhead) * ClosestPerMetre);
            float factor = Mathf.Max(now.magnitude, closest) / Mathf.Max(before.magnitude, closest);
            Quaternion turn = before.magnitude > closest && now.magnitude > closest ? Quaternion.FromToRotation(before, now) : Quaternion.identity;

            Turn(turn, (_point + _otherPoint) * 0.5f, (point + otherPoint) * 0.5f, Mathf.Min(factor, longest / Factor));
            _hand = hand;
            _point = point;
            _otherPoint = otherPoint;
        }

        // One hand goes on alone, the one that joined or the first, with the object snapped again.
        public void EndBoth(Pose hand, bool isOther, float step, float longestSide)
        {
            Settle(step, longestSide);
            _hand = hand;
            if (isOther)
                Ahead = OtherAhead;
        }

        // Step 0 is free. Longest side in metres, for resizing in steps.
        public Pose Snapped(float step, float longestSide, out float factor)
        {
            factor = EditSnap.Factor(Factor, longestSide, step);
            if (step <= 0f)
                return Exact;
            Quaternion rotation = EditSnap.Rotation(Start.rotation, Exact.rotation);
            // Around the middle: turned upright, it stays in the hand.
            Vector3 position = Centre - rotation * _bounds.center * factor;
            return new Pose(EditSnap.Position(Start.position, _startLowest, position, Lowest(rotation, factor), step,
                Vector3.Distance(_hand.position, Centre)), rotation);
        }

        void Settle(float step, float longestSide)
        {
            Exact = Snapped(step, longestSide, out float factor);
            Factor = factor;
        }

        static Vector3 Held(Pose hand, float ahead) => hand.position + hand.rotation * Vector3.forward * ahead;

        void Turn(Quaternion turn, Vector3 pivot, Vector3 newPivot, float factor)
        {
            Exact = new Pose(newPivot + turn * (Exact.position - pivot) * factor, (turn * Exact.rotation).normalized);
            Factor *= factor;
        }

        float Lowest(Quaternion rotation, float factor)
        {
            Vector3 up = Quaternion.Inverse(rotation) * Vector3.up;
            Vector3 extents = _bounds.extents;
            float half = Mathf.Abs(up.x) * extents.x + Mathf.Abs(up.y) * extents.y + Mathf.Abs(up.z) * extents.z;
            return (Vector3.Dot(up, _bounds.center) - half) * factor;
        }
    }
}
