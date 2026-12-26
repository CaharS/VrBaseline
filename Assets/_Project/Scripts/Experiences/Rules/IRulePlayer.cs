using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Experiences.Rules
{
    // What rules can do to the player and to the game as a whole.
    public interface IRulePlayer
    {
        // Onto the ground at this place, looking this way.
        void Bring(Vector3 position, Vector3 forward);

        void PutBack();

        // Where the player is now is where they come back to.
        void Remember();

        // Without seconds they stay.
        void SetEdges(ViewEdges edges, float strength, float seconds);

        void SetFilter(ViewFilter filter, float strength, float seconds);

        void Vibrate(float strength, float seconds);

        void Finish(string words);
    }
}
