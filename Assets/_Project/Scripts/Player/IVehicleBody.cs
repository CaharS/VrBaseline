using UnityEngine;

namespace VrBaseline.Player
{
    // A vehicle the player does not sit in but is. The view turns along with its frame, which only leans under a camera
    // that is fixed to it. The slide limit is how far the head may move from its eyes.
    public interface IVehicleBody : ISeat
    {
        // All of it, the way others see it.
        Transform Whole { get; }
        // How big the player is as this vehicle, as a share of their own size.
        float PlayerSize { get; }
        // The view is a camera on it, and of the player's head only the turning counts.
        bool FixesCamera { get; }
        // Counts how often it has put itself somewhere else at once.
        int Jumps { get; }
        void Drive(in VehicleControls controls);
        // Moves it at once to where the player is: its eyes there, or on the ground below, looking ahead.
        void PlaceAt(Vector3 eyes, Quaternion ahead);
    }
}
