using UnityEngine;

namespace VrBaseline.Player
{
    // Steers a fall with the arms, like a skydiver: the player drifts to where both arms point together. Arms held out
    // to both sides cancel each other, and hanging arms say nothing. The faster the fall, the more the air carries.
    public static class FallSteering
    {
        // A step or a jump off a crate stays as it is.
        const float FirstSpeed = 4f;
        const float DriftPerSpeed = 0.5f;
        const float MostDrift = 12f;
        const float GainTime = 0.6f;

        // Hands this far below the shoulders hang; seen from a player of the usual size.
        const float Hanging = 0.4f;
        const float Raised = 0.15f;
        const float ShortestReach = 0.15f;
        const float FullReach = 0.75f;

        // Level and at most 1 long, in the space of the body.
        public static Vector3 Direction(BodyEstimate body, Vector3 leftHand, Vector3 rightHand)
        {
            Vector3 reach = (Reach(body, -1f, leftHand) + Reach(body, 1f, rightHand)) * 0.5f;
            float length = reach.magnitude;
            return length > ShortestReach ? reach * (Mathf.InverseLerp(ShortestReach, FullReach, length) / length) : Vector3.zero;
        }

        static Vector3 Reach(BodyEstimate body, float side, Vector3 hand)
        {
            Vector3 reach = hand - body.Shoulder(side);
            float raised = Mathf.InverseLerp(-Hanging, -Raised, reach.y / body.Size);
            reach.y = 0f;
            return Vector3.ClampMagnitude(reach / body.ArmLength, 1f) * raised;
        }

        // How fast the player drifts next, over the ground.
        public static Vector3 Drift(Vector3 drift, Vector3 direction, float fallSpeed, float deltaTime)
        {
            float most = Mathf.Min(MostDrift, Mathf.Max(0f, fallSpeed - FirstSpeed) * DriftPerSpeed);
            return Vector3.Lerp(drift, direction * most, 1f - Mathf.Exp(-deltaTime / GainTime));
        }
    }
}
