using UnityEngine;

namespace VrBaseline.Authoring
{
    // An object being carried by one hand, or turned and resized between two. It keeps the exact pose; snapping
    // only changes what is shown and saved, so nothing gets lost between two steps of the grid.
    public sealed class ObjectDrag
    {
        const float ClosestAhead = 0.1f;
        const float ClosestHands = 0.05f;
        const float WithinReach = 0.5f;

        readonly Bounds _bounds;
        readonly float _startLowest;
        Pose _hand;
        Vector3 _otherHand;
        bool _betweenHands;

        // Bounds are along the object's own axes.
        public ObjectDrag(Pose start, Bounds bounds, Pose hand)
        {
            Start = start;
            Exact = start;
            Factor = 1f;
            _bounds = bounds;
            _hand = hand;
            _startLowest = Lowest(start.rotation, 1f);
        }

        public Pose Start { get; }
        public Pose Exact { get; private set; }
        public float Factor { get; private set; }

        Vector3 Centre => Exact.position + Exact.rotation * _bounds.center * Factor;

        // Goes on from where the object is, with another hand or after a second hand let go.
        public void TakeOver(Pose hand) => _hand = hand;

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
                Exact = new Pose(Exact.position + ahead * (Mathf.Max(closest, distance + reach) - distance), Exact.rotation);
            }
            if (turn != 0f)
                Turn(Quaternion.AngleAxis(turn, Vector3.up), Centre, Centre, 1f);
        }

        public void StartBoth(Pose hand, Vector3 otherHand, float viewScale)
        {
            _hand = hand;
            _otherHand = otherHand;
            // Something far away turns and grows around itself, something in the hands between them.
            Vector3 middle = (hand.position + otherHand) * 0.5f;
            _betweenHands = Vector3.Distance(middle, Centre) < WithinReach * viewScale + _bounds.extents.magnitude * Factor;
        }

        public void FollowBoth(Pose hand, Vector3 otherHand, float viewScale, float longest)
        {
            Vector3 before = _otherHand - _hand.position;
            Vector3 now = otherHand - hand.position;
            Vector3 middleBefore = (_otherHand + _hand.position) * 0.5f;
            Vector3 middle = (otherHand + hand.position) * 0.5f;
            float closest = ClosestHands * viewScale;
            float factor = Mathf.Max(now.magnitude, closest) / Mathf.Max(before.magnitude, closest);
            factor = Mathf.Min(factor, longest / Factor);

            Vector3 pivot = _betweenHands ? middleBefore : Centre;
            Vector3 newPivot = pivot + middle - middleBefore;
            Turn(Quaternion.FromToRotation(before, now), pivot, newPivot, 1f);
            // It grows upwards, or everything that stands on a floor would sink into it.
            newPivot.y = Exact.position.y + Lowest(Exact.rotation, Factor);
            Turn(Quaternion.identity, newPivot, newPivot, factor);
            _hand = hand;
            _otherHand = otherHand;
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
