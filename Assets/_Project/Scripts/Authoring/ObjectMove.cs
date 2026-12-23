using UnityEngine;

namespace VrBaseline.Authoring
{
    // The selection pulled by one of its arrows: it moves along that axis of the world and never turns.
    public sealed class ObjectMove : HandlePull
    {
        readonly Pose _start;
        readonly float _lowest;

        // Bounds are along the axes of the pose.
        public ObjectMove(Pose start, Bounds bounds, int axis)
        {
            _start = start;
            // Heights snap by the lowest point, like when it is carried.
            _lowest = axis == 1 ? EditSnap.Lowest(bounds, start.rotation) : 0f;
            Axis = axis;
            Pose = start;
        }

        public int Axis { get; }
        public override Vector3 Origin => _start.position;
        public override Vector3 Direction => MoveArrows.Direction(Axis);

        public override void Pull(float distance, float step)
        {
            Vector3 position = _start.position;
            position[Axis] = EditSnap.Along(position[Axis] + _lowest, distance, step) - _lowest;
            Pose = new Pose(position, _start.rotation);
        }
    }
}
