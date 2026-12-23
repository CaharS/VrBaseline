using UnityEngine;

namespace VrBaseline.Player
{
    // Where the hands are, in the space of the rig, and which of them hold on.
    public struct ClimbingHands
    {
        public Vector3 Left;
        public Vector3 Right;
        public bool LeftHolds;
        public bool RightHolds;

        // Side: -1 left, 1 right.
        public readonly Vector3 At(float side) => side < 0f ? Left : Right;
        public readonly bool Holds(float side) => side < 0f ? LeftHolds : RightHolds;
    }
}
