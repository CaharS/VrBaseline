using UnityEngine;

namespace VrBaseline.Player
{
    // A vehicle the player does not sit in but is. The slide limit is how far the head may move from its eyes.
    public interface IVehicleBody : ISeat
    {
        // How big the player is as this vehicle, as a share of their own size.
        float PlayerSize { get; }
        // Way: where the sticks point, in the world, at most 1 to a side. Facing: where the player's own body points.
        void Steer(Vector3 way, Quaternion facing);
        // Moves it at once, so that its eyes are here.
        void PlaceEyes(Vector3 eyes);
    }
}
