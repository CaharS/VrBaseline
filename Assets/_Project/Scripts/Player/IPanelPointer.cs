using UnityEngine;

namespace VrBaseline.Player
{
    // What a panel knows about whoever points at it: a controller, or the mouse at the monitor.
    public interface IPanelPointer
    {
        Transform PointingHand { get; }

        // Holds a value on a panel and changes it, wherever it goes meanwhile.
        bool IsTurning { get; set; }

        void Buzz(float strength);
    }
}
