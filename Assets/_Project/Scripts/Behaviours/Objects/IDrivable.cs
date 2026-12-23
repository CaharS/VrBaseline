using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Moves an object as its driver wants. It has a body of its own and rules of its own for it.
    public interface IDrivable
    {
        // Stays where it is put, also in the air. Otherwise it stands on the ground.
        bool Flies { get; }
        // Counts how often it has put itself somewhere else at once.
        int Jumps { get; }
        void Drive(in VehicleControls controls);
        // At once and standing still.
        void Place(Vector3 position, Quaternion rotation);
    }
}
