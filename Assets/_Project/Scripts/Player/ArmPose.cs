using UnityEngine;

namespace VrBaseline.Player
{
    // An arm between the estimated shoulder and the tracked hand. The elbow is a guess: it hangs down and outwards,
    // on the far side of the thumb and in line with the hand. In the space of the body estimate.
    public struct ArmPose
    {
        public const float UpperArm = 0.3f;
        public const float Forearm = 0.255f;
        public const float UsualLength = UpperArm + Forearm;

        // Seen from the controller's pointing pose.
        public static readonly Vector3 HandToPalm = new Vector3(0f, -0.035f, -0.085f);
        public static readonly Vector3 HandToWrist = new Vector3(0f, -0.045f, -0.145f);
        public static readonly Vector3 HandToElbow = new Vector3(0f, -0.2f, -0.98f);

        const float ThumbWeight = 0.5f;
        const float HandWeight = 0.6f;
        // A folded arm swings its elbow furthest, and there the hand tells best where to.
        const float FoldedHandWeight = 3f;
        // The shoulder itself goes along with a far or high hand.
        const float ShoulderReach = 0.07f;
        const float ShoulderLift = 0.045f;
        const float ReachFrom = 0.97f;
        // A hand further from the shoulder than anybody reaches has been put down. Never judged by the guessed size:
        // whoever is taller than guessed would lose the arm by stretching it.
        const float LostHand = 1.1f;

        public Vector3 Shoulder;
        public Vector3 Elbow;
        public Vector3 Wrist;
        // False: the hand is out of reach, so the arm hangs down.
        public bool HoldsHand;

        // Side: -1 left, 1 right.
        public static ArmPose Solve(BodyEstimate body, float side, Vector3 hand, Quaternion handTurn)
        {
            float length = body.ArmLength;
            float size = length / UsualLength;
            float upper = UpperArm * size;
            float fore = Forearm * size;
            Quaternion facing = body.Facing;
            Vector3 up = body.ChestTurn * Vector3.up;

            ArmPose arm;
            arm.Shoulder = body.Shoulder(side);
            arm.Wrist = hand + handTurn * HandToWrist;
            Vector3 reach = arm.Wrist - arm.Shoulder;
            arm.HoldsHand = reach.sqrMagnitude < LostHand * LostHand;
            if (!arm.HoldsHand)
            {
                arm.Wrist = arm.Shoulder + facing * new Vector3(side * 0.06f, -0.98f, 0.12f) * length;
                reach = arm.Wrist - arm.Shoulder;
            }

            arm.Shoulder += up * (ShoulderLift * size * Mathf.Clamp01(Vector3.Dot(reach, up) / length));
            reach = arm.Wrist - arm.Shoulder;
            float distance = Mathf.Max(0.001f, reach.magnitude);
            Vector3 along = reach / distance;
            float extra = Mathf.Clamp(distance - ReachFrom * length, 0f, ShoulderReach * size) * Mathf.Clamp01(1f + Vector3.Dot(along, up));
            arm.Shoulder += along * extra;
            distance -= extra;

            // Longer arms than expected: both parts stretch, so the arm always ends at the hand.
            float stretch = Mathf.Max(1f, distance / (length * 0.999f));
            upper *= stretch;
            fore *= stretch;
            float before = (upper * upper + distance * distance - fore * fore) / (2f * distance);
            // No arm folds until the wrist is in the shoulder, but the estimate may put it there. The forearm gives
            // way then, or the elbow would swing around with every small move.
            float folded = Mathf.InverseLerp(0.26f, 0.12f, distance / size);
            before = Mathf.Lerp(before, distance * 0.5f, folded);

            Vector3 local = Quaternion.Inverse(facing) * along;
            float high = Mathf.InverseLerp(-0.1f, 0.8f, local.y) * (1f - folded);
            float across = Mathf.Clamp01(-side * local.x * 1.5f) * (1f - folded);
            var rest = new Vector3(side * Mathf.Max(Mathf.Lerp(0.35f, 0.9f, high), across), -1f + 0.5f * across, Mathf.Lerp(-0.4f, 0.35f, high));
            Vector3 toElbow = facing * rest;
            if (arm.HoldsHand)
            {
                float hands = Mathf.Lerp(HandWeight, FoldedHandWeight, Mathf.InverseLerp(0.4f, 0.15f, distance / size));
                toElbow += handTurn * (HandToElbow * hands + Vector3.down * ThumbWeight);
            }
            // All of it along the arm would say nothing about the elbow: then it goes outwards.
            float alike = Vector3.Dot(toElbow, along);
            float squared = toElbow.sqrMagnitude;
            float unclear = alike * alike / squared;
            toElbow += facing * new Vector3(side * 0.8f, 0f, rest.z * 1.5f) * (unclear * unclear * Mathf.Sqrt(squared));
            toElbow -= along * (Vector3.Dot(toElbow, along) * (1f - folded));
            float aside = Mathf.Sqrt(Mathf.Max(0f, upper * upper - before * before));
            arm.Elbow = arm.Shoulder + along * before + toElbow.normalized * aside;
            return arm;
        }
    }
}
