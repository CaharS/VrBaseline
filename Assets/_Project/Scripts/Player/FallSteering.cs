using UnityEngine;

namespace VrBaseline.Player
{
    // Steers a fall like a skydiver who lies on the air. Arms swept back dive ahead, arms reaching ahead push back, and
    // the player slips to the side of the lower hand. Arms held out evenly stay over the same spot, and hanging arms say
    // nothing. The faster the fall, the more the air carries.
    public static class FallSteering
    {
        // A step or a jump off a crate stays as it is.
        const float FirstSpeed = 4f;
        const float DriftPerSpeed = 0.5f;
        const float MostDrift = 12f;
        const float GainTime = 0.6f;

        // Everything as a share of the arm. A hand this far below the shoulder hangs, and pushes nothing ahead of it.
        const float Hanging = 0.7f;
        const float Raised = 0.3f;
        // Nobody holds their arms exactly to the side, and most hold them a little ahead.
        const float SweptFrom = 0.15f;
        const float FullySwept = 0.6f;
        const float AheadFrom = 0.4f;
        const float FullyAhead = 1f;
        const float BackShare = 0.6f;
        // How much lower one hand is than the other.
        const float TiltFrom = 0.25f;
        const float FullTilt = 1.1f;

        // Level and at most 1 long, in the space of the body.
        public static Vector3 Direction(BodyEstimate body, Vector3 leftHand, Vector3 rightHand)
        {
            Vector3 left = Reach(body, -1f, leftHand);
            Vector3 right = Reach(body, 1f, rightHand);
            float ahead = Mathf.InverseLerp(SweptFrom, FullySwept, -(left.z + right.z) * 0.5f)
                - Mathf.InverseLerp(AheadFrom, FullyAhead, (PushedAhead(left) + PushedAhead(right)) * 0.5f) * BackShare;
            float tilt = left.y - right.y;
            float aside = Mathf.Sign(tilt) * Mathf.InverseLerp(TiltFrom, FullTilt, Mathf.Abs(tilt));
            return body.Facing * Vector3.ClampMagnitude(new Vector3(aside, 0f, ahead), 1f);
        }

        // From where the shoulder really is, however the body seems to lie.
        static Vector3 Reach(BodyEstimate body, float side, Vector3 hand) =>
            Quaternion.Inverse(body.Facing) * (hand - body.StandingShoulder(side)) / body.ArmLength;

        static float PushedAhead(Vector3 reach) => reach.z * Mathf.InverseLerp(-Hanging, -Raised, reach.y);

        // How fast the player drifts next, over the ground.
        public static Vector3 Drift(Vector3 drift, Vector3 direction, float fallSpeed, float deltaTime)
        {
            float most = Mathf.Min(MostDrift, Mathf.Max(0f, fallSpeed - FirstSpeed) * DriftPerSpeed);
            return Vector3.Lerp(drift, direction * most, 1f - Mathf.Exp(-deltaTime / GainTime));
        }
    }
}
