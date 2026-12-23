using UnityEngine;

namespace VrBaseline.Player
{
    // What the player tells a vehicle they are. The sticks have no dead zone left to see to.
    public readonly struct VehicleControls
    {
        // One direction, at most 1 long.
        public readonly Vector2 Left;
        // Two controls of their own: aside and up.
        public readonly Vector2 Right;
        // Where the player looks, without up and down.
        public readonly Quaternion Ahead;
        // Where the player's own body points.
        public readonly Quaternion Facing;

        public VehicleControls(Vector2 left, Vector2 right, Quaternion ahead, Quaternion facing)
        {
            Left = left;
            Right = right;
            Ahead = ahead;
            Facing = facing;
        }
    }
}
