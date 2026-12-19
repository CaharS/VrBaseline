using UnityEngine;

namespace VrBaseline.Player
{
    public interface ISeat
    {
        // Origin at the floor of the seat, forward where the player looks.
        Transform Frame { get; }
        float EnterRadius { get; }
        // Eye height above the seat origin when sitting down.
        float EyeHeight { get; }
        // How far the player can pull themselves away from the seat's centre, in both directions.
        Vector3 SlideLimit { get; }
        // Where the player stands after leaving, in seat space.
        Vector3 ExitOffset { get; }
        void SetOccupied(bool occupied);
    }
}
