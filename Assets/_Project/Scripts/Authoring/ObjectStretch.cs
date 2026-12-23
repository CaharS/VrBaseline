using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // One side of the selection pulled by its handle, while the opposite side stays where it is.
    public sealed class ObjectStretch
    {
        readonly Pose _start;
        readonly Bounds _bounds;
        readonly ObjectShape _shape;
        readonly Vector3 _size;
        readonly bool _single;
        readonly int _axis;
        readonly float _side;

        // Handles 0 to 5: x, y and z, each first the near and then the far side. Without data it is a group.
        public ObjectStretch(Pose start, Bounds bounds, ObjectData data, int handle)
        {
            _start = start;
            _bounds = bounds;
            _single = data != null && ObjectSizing.IsSingleShape(data);
            _shape = _single ? data.shape : ObjectShape.None;
            _size = _single ? data.size : bounds.size;
            _axis = handle / 2;
            _side = handle % 2 == 0 ? -1f : 1f;
            Pose = start;
            Size = _size;
            Factor = 1f;
        }

        public Pose Pose { get; private set; }
        // Of a single shape; its factor stays 1. Whatever is made of parts changes its factor instead.
        public Vector3 Size { get; private set; }
        public float Factor { get; private set; }
        public bool IsSingle => _single;

        public Vector3 Direction => _start.rotation * Axis(_axis) * _side;
        public Vector3 Origin => _start.position + _start.rotation * HandlePosition(_bounds, _axis * 2 + (_side > 0f ? 1 : 0));

        // How far the handle was pulled outwards, in metres.
        public void Pull(float distance, float step)
        {
            float length = _bounds.size[_axis];
            float wanted = Mathf.Clamp(EditSnap.Length(length + distance, step), ObjectSizing.Shortest, ObjectSizing.Longest);
            // Until it is clearly pulled, an odd size stays.
            if (step > 0f && Mathf.Abs(distance) < step * 0.5f)
                wanted = length;

            Vector3 fixedSide = HandlePosition(_bounds, _axis * 2 + (_side > 0f ? 0 : 1));
            Vector3 moved = fixedSide;
            if (_single)
            {
                Size = wanted == length ? _size : ObjectSizing.Stretch(_shape, _size, _axis, wanted);
                moved[_axis] = -_side * Size[_axis] * 0.5f;
            }
            else
            {
                Factor = wanted / length;
                moved *= Factor;
            }
            Pose = new Pose(_start.position + _start.rotation * (fixedSide - moved), _start.rotation);
        }

        public static Vector3 HandlePosition(in Bounds bounds, int handle)
        {
            Vector3 position = bounds.center;
            position[handle / 2] += (handle % 2 == 0 ? -1f : 1f) * bounds.extents[handle / 2];
            return position;
        }

        // Where on a line the ray passes closest; false when they run side by side.
        public static bool TryAlongLine(Vector3 origin, Vector3 direction, Ray ray, out float distance)
        {
            distance = 0f;
            float along = Vector3.Dot(direction, ray.direction);
            float spread = 1f - along * along;
            if (spread < 0.02f)
                return false;
            Vector3 offset = ray.origin - origin;
            distance = (Vector3.Dot(offset, direction) - Vector3.Dot(offset, ray.direction) * along) / spread;
            return true;
        }

        static Vector3 Axis(int axis) => axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;
    }
}
