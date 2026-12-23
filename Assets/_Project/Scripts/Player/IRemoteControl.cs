using UnityEngine;

namespace VrBaseline.Player
{
    // What the player steers a vehicle with from afar, while their own body stays behind with it in its hand.
    public interface IRemoteControl
    {
        Transform Whole { get; }
        // From now on it is where the hand of the body left behind is seen.
        void Take();
        // In hand: the player is back in that body, and goes on holding it if their hand is still closed.
        void LetGo(bool inHand);
    }
}
