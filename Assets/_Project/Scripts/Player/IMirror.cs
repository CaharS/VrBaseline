using UnityEngine;

namespace VrBaseline.Player
{
    public interface IMirror
    {
        // The middle of the reflecting surface, forward to where the player stands.
        Pose Surface { get; }
        // Width and height in the world, in metres.
        Vector2 Size { get; }
    }
}
