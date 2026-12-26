using System;
using UnityEngine;

namespace VrBaseline.Authoring
{
    // Where the editing tools are used from: in the headset, or at the monitor.
    public interface IEditView
    {
        // Before it jumps, so nothing held by the tools jumps along.
        event Action Changing;

        Transform Eye { get; }
        // How many times larger than life whoever edits is.
        float Scale { get; }
        // Looks at a place instead of standing there. New objects go to that place.
        bool IsAbove { get; }
        bool CanHoldSpace { get; }

        // The place on the ground this is about. False when there is no ground.
        bool TryFindPlace(out Vector3 place);
        void HoldSpace(Transform hand);
        void ReleaseSpace(Transform hand);
    }
}
