using UnityEngine;

namespace VrBaseline.Admin
{
    // Where a thing goes that is dragged with the mouse: over a level plane through the point it was taken at, or
    // straight up and down.
    public sealed class MouseCarry
    {
        // Times the distance it was taken at. Near the horizon the plane goes on for ever.
        const float Farthest = 5f;

        Ray _ray;
        float _reach;
        bool _lifts;
        Vector3 _normal;
        // From where the ray meets the plane to the point, so that nothing jumps when the direction changes.
        Vector3 _offset;

        public Vector3 Point { get; private set; }
        public float Turn { get; private set; }

        public void Begin(Ray ray, float distance)
        {
            _ray = ray;
            _reach = distance * Farthest;
            _lifts = false;
            _normal = Vector3.up;
            _offset = Vector3.zero;
            Point = ray.GetPoint(distance);
            Turn = 0f;
        }

        public void Move(Ray ray, bool lifts, float turn)
        {
            Turn += turn;
            if (lifts != _lifts)
            {
                _lifts = lifts;
                Vector3 ahead = Vector3.ProjectOnPlane(_ray.direction, Vector3.up);
                _normal = lifts && ahead.sqrMagnitude > 1e-4f ? ahead.normalized : Vector3.up;
                _offset = Vector3.zero;
                _offset = TryMeet(_ray, out Vector3 from) ? Point - from : Vector3.zero;
            }
            _ray = ray;
            if (!TryMeet(ray, out Vector3 met))
                return;
            met += _offset;
            Point = lifts ? new Vector3(Point.x, met.y, Point.z) : new Vector3(met.x, Point.y, met.z);
        }

        bool TryMeet(Ray ray, out Vector3 met)
        {
            met = default;
            float along = Vector3.Dot(ray.direction, _normal);
            if (Mathf.Abs(along) < 1e-4f)
                return false;
            float distance = Vector3.Dot(Point - _offset - ray.origin, _normal) / along;
            if (distance < 0f || distance > _reach)
                return false;
            met = ray.GetPoint(distance);
            return true;
        }
    }
}
