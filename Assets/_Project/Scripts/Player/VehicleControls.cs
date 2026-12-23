using UnityEngine;

namespace VrBaseline.Player
{
    // What the player tells a vehicle they are. No dead zones are left to see to.
    public readonly struct VehicleControls
    {
        // One direction, at most 1 long.
        public readonly Vector2 Left;
        // Two controls of their own that work at the same time: aside and up.
        public readonly Vector2 Right;
        // The triggers, from 0 to 1.
        public readonly float Gas;
        public readonly float Brake;

        public VehicleControls(Vector2 left, Vector2 right, float gas, float brake)
        {
            Left = left;
            Right = right;
            Gas = gas;
            Brake = brake;
        }
    }
}
