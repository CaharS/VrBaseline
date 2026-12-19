using UnityEngine;

namespace VrBaseline.Player
{
    // Grip strength of one hand, 1 = fresh, 0 = it lets go. The load decides: above the rest limit the
    // hand tires, below it the hand recovers, so sharing the weight between two hands is a rest.
    public static class ClimbFatigue
    {
        public static float LoadPerHand(float totalKg, int holdingHands) =>
            holdingHands > 0 ? totalKg / holdingHands : 0f;

        // enduranceSeconds: how long one fresh hand holds the player's full weight.
        public static float Step(float strength, float loadKg, float playerKg, float restKg, float enduranceSeconds, float deltaTime)
        {
            float span = Mathf.Max(1f, playerKg - restKg);
            float rate = (loadKg - restKg) / span / Mathf.Max(0.1f, enduranceSeconds);
            return Mathf.Clamp01(strength - rate * deltaTime);
        }
    }
}
