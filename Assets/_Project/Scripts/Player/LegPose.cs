using UnityEngine;

namespace VrBaseline.Player
{
    // A leg between the estimated hip and an ankle. A foot out of reach stands on its toes, or on its heel when it is
    // ahead, and further away it leaves the ground: the leg never gets longer. In the space of the body estimate.
    public struct LegPose
    {
        public const float Thigh = 0.4f;
        public const float Shin = 0.39f;
        public const float Length = Thigh + Shin;
        public const float AnkleHeight = 0.075f;
        const float ToeAhead = 0.12f;
        const float HeelBehind = 0.06f;
        // The foot is this far ahead when it rests on the heel alone.
        const float OnHeelFrom = 0.25f;
        public const float HalfHips = 0.088f;
        const float HipBelowWaist = 0.05f;
        // Not quite straight, so the knee always knows where to bend.
        const float Straight = 0.998f;
        const float Shortest = 0.12f;

        public Vector3 Hip;
        public Vector3 Knee;
        public Vector3 Ankle;
        public Quaternion FootTurn;

        // Side: -1 left, 1 right.
        public static Vector3 HipOf(BodyEstimate body, float side) =>
            body.Waist + body.WaistTurn * new Vector3(side * HalfHips, -HipBelowWaist, 0f) * body.Size;

        public static LegPose Solve(BodyEstimate body, float side, Vector3 ankle, Quaternion footTurn)
        {
            float size = body.Size;
            LegPose leg;
            leg.Hip = HipOf(body, side);
            leg.Ankle = ankle;
            leg.FootTurn = footTurn;
            Vector3 reach = ankle - leg.Hip;
            float distance = Mathf.Max(0.001f, reach.magnitude);
            Vector3 along = reach / distance;
            float longest = Length * Straight * size;
            if (distance > longest)
            {
                float ahead = Vector3.Dot(reach, footTurn * Vector3.forward) / (OnHeelFrom * size);
                Vector3 toContact = footTurn * new Vector3(0f, -AnkleHeight, Mathf.Lerp(ToeAhead, -HeelBehind, ahead)) * size;
                leg.Ankle = leg.Hip + along * longest;
                leg.FootTurn = Quaternion.FromToRotation(toContact, ankle + toContact - leg.Ankle) * footTurn;
                distance = longest;
            }

            float bent = 1f - distance / longest;
            float inReach = Mathf.Max(distance, Shortest * size);
            float upper = Thigh * size;
            float lower = Shin * size;
            float before = (upper * upper + inReach * inReach - lower * lower) / (2f * inReach);
            // Forwards, and up when the leg itself points forwards; apart when crouching.
            Vector3 toKnee = body.HipFacing * new Vector3(side * (0.1f + 0.5f * bent), 0.35f, 1f) + footTurn * new Vector3(0f, 0f, 0.5f);
            // Lying on the air they point down, and the feet are up.
            toKnee = Vector3.Lerp(toKnee.normalized, body.HipFacing * new Vector3(side * 0.3f, -1f, 0f), body.Lying);
            toKnee -= along * Vector3.Dot(toKnee, along);
            leg.Knee = leg.Hip + along * before + toKnee.normalized * Mathf.Sqrt(Mathf.Max(0f, upper * upper - before * before));
            return leg;
        }
    }
}
