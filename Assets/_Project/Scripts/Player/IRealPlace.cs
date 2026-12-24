using UnityEngine;

namespace VrBaseline.Player
{
    // Stands for something in the player's real room, such as the pole in a tram.
    public interface IRealPlace
    {
        RealThingKind Kind { get; }
        // How far the player may be moved for it, in metres.
        float Reach { get; }
        Transform Frame { get; }
        // Turned as it is measured: a pole runs along its own up, everything else has its back in its own ahead.
        Vector3 Size { get; }

        // While the real one is there, this one must not hold the player back as well.
        void SetMatched(bool matched);
    }
}
