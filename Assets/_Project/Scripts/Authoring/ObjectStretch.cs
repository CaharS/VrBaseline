using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // One side of the selection pulled by its handle, while the opposite side stays where it is.
    public sealed class ObjectStretch : HandlePull
    {
        public const int HandleCount = 6;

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
        }

        // Of a single shape; its factor stays 1. Whatever is made of parts changes its factor instead.
        public Vector3 Size { get; private set; }
        public bool IsSingle => _single;

        public override Vector3 Direction => _start.rotation * MoveArrows.Direction(_axis) * _side;
        public override Vector3 Origin => _start.position + _start.rotation * HandlePosition(_bounds, _axis * 2 + (_side > 0f ? 1 : 0));

        public override void Pull(float distance, float step)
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
    }
}
