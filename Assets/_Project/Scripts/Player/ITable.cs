using UnityEngine;

namespace VrBaseline.Player
{
    // Stands where the player's real table is, for whoever sits at it in their real seat.
    public interface ITable
    {
        // How far a seat may move for that, in metres.
        float UpLimit { get; }
        float AheadLimit { get; }

        // The place on its edge, on top, right in front of somebody, and the way across the table from there.
        Pose EdgeFor(Vector3 eyes);
    }
}
