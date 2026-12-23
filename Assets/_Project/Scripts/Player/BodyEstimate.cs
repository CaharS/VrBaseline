using UnityEngine;

namespace VrBaseline.Player
{
    // Guesses where the body is. Only the head and the hands are tracked: the trunk hangs below the neck and leans
    // when the player crouches, and it turns after the head and the raised hands. Everything is in the rig's own
    // space, with the floor at 0.
    public class BodyEstimate
    {
        // Lengths of a player whose eyes are this high; other players get them in proportion.
        public const float UsualEyes = 1.6f;
        public const float WaistToShoulders = 0.468f;
        public const float HalfShoulders = 0.17f;
        const float ShouldersToNeck = 0.1f;
        // The joint itself sits below the line of the shoulders.
        const float JointBelowShoulders = 0.028f;
        const float HalfFeet = 0.1f;

        const float LowestEyes = 1.3f;
        const float HighestEyes = 2.05f;
        const float GrowTime = 3f;
        const float ShrinkTime = 20f;
        const float StillUpright = 0.88f;

        const float LowestWaist = 0.35f;
        const float MostLean = 40f;
        const float LeanPerDrop = 110f;

        const float SteepLook = 0.7f;
        const float LookingDown = -0.5f;
        const float FreeYaw = 15f;
        const float FreeYawLookingDown = 60f;
        const float TurnTime = 0.2f;
        const float HandPull = 0.5f;

        // From the eyes to the joint the head nods on, so nodding does not move the body.
        static readonly Vector3 EyesToNeck = new Vector3(0f, -0.12f, -0.09f);
        const float SpineBeforeNeck = 0.03f;
        // The neck does part of a nod, so its top goes ahead of the trunk.
        const float NeckShareOfNod = 0.4f;

        float _yaw;
        bool _known;

        // How high the eyes are when the player stands up straight.
        public float StandingEyes { get; private set; } = UsualEyes;
        public float Size => StandingEyes / UsualEyes;
        public Quaternion Facing { get; private set; } = Quaternion.identity;
        public Quaternion ChestTurn { get; private set; } = Quaternion.identity;
        public Vector3 Neck { get; private set; }
        // Middle of the line between the shoulders.
        public Vector3 Shoulders { get; private set; }
        public Vector3 Waist { get; private set; }

        public void Move(Vector3 head, Quaternion headTurn, Vector3 leftHand, Vector3 rightHand, float deltaTime)
        {
            Neck = head + headTurn * EyesToNeck;
            // Not from the eyes themselves: they sink with every look at the floor.
            Measure(Neck.y - EyesToNeck.y, deltaTime);
            Turn(headTurn, leftHand, rightHand, deltaTime);
            Bend(headTurn);
        }

        // Side: -1 left, 1 right.
        public Vector3 Shoulder(float side) => Shoulders + ChestTurn * new Vector3(side * HalfShoulders, -JointBelowShoulders, 0f) * Size;

        public Vector3 Foot(float side)
        {
            Vector3 foot = Neck + Facing * new Vector3(side * HalfFeet, 0f, 0f);
            foot.y = 0f;
            return foot;
        }

        // Rises to the height the player stands at. A headset lifted over the head for a moment, or handed to
        // somebody shorter, wears off again.
        void Measure(float eyes, float deltaTime)
        {
            float height = Mathf.Clamp(eyes, LowestEyes, HighestEyes);
            if (!_known)
            {
                // Before the first tracked pose the head lies on the floor.
                if (eyes < 0.3f)
                    return;
                _known = true;
                StandingEyes = height;
            }
            else if (height > StandingEyes)
                StandingEyes = Mathf.Lerp(StandingEyes, height, Blend(deltaTime, GrowTime));
            else if (eyes > StandingEyes * StillUpright)
                StandingEyes = Mathf.Lerp(StandingEyes, height, Blend(deltaTime, ShrinkTime));
        }

        void Turn(Quaternion headTurn, Vector3 leftHand, Vector3 rightHand, float deltaTime)
        {
            Vector3 look = headTurn * Vector3.forward;
            // Looking steeply up or down the forward direction turns unreliable; the top of the head takes over.
            Vector3 ahead = look.y < -SteepLook ? headTurn * Vector3.up : look.y > SteepLook ? headTurn * Vector3.down : look;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.0001f)
                return;
            ahead = ahead.normalized + Pull(leftHand) + Pull(rightHand);

            float away = Mathf.DeltaAngle(_yaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
            // Looking down for something on the hip must not turn the hip away.
            float past = Mathf.Abs(away) - (look.y < LookingDown ? FreeYawLookingDown : FreeYaw);
            if (past > 0f)
                _yaw = Mathf.Repeat(_yaw + Mathf.Sign(away) * past * Blend(deltaTime, TurnTime), 360f);
            Facing = Quaternion.Euler(0f, _yaw, 0f);
        }

        // A hand held out in front says where the chest points. One at the hip or behind the back says nothing.
        Vector3 Pull(Vector3 hand)
        {
            float raised = Mathf.InverseLerp(Waist.y + 0.05f, Waist.y + 0.3f, hand.y);
            Vector3 reach = hand - Neck;
            reach.y = 0f;
            float distance = reach.magnitude;
            if (raised <= 0f || distance < 0.01f)
                return Vector3.zero;
            float inFront = Mathf.Max(0f, Vector3.Dot(reach / distance, Facing * Vector3.forward));
            return reach / distance * (HandPull * raised * inFront * Mathf.Clamp01(distance / (0.55f * Size)));
        }

        // Crouching is partly bending forward, and the lower the head the more of it.
        void Bend(Quaternion headTurn)
        {
            float trunk = WaistToShoulders * Size;
            float neck = ShouldersToNeck * Size;
            float drop = Mathf.Max(0f, StandingEyes + EyesToNeck.y - Neck.y - 0.03f);
            float lean = Mathf.Min(MostLean, drop / StandingEyes * LeanPerDrop);
            float lowest = Mathf.Acos(Mathf.Clamp01((Neck.y - LowestWaist) / (trunk + neck))) * Mathf.Rad2Deg;
            ChestTurn = Facing * Quaternion.Euler(Mathf.Max(lean, lowest), 0f, 0f);
            float nod = Mathf.Asin(Mathf.Clamp(-(headTurn * Vector3.forward).y, -1f, 1f)) * Mathf.Rad2Deg * NeckShareOfNod;
            Shoulders = Neck + Facing * new Vector3(0f, 0f, SpineBeforeNeck) - ChestTurn * Quaternion.Euler(nod, 0f, 0f) * new Vector3(0f, neck, 0f);
            Waist = Shoulders - ChestTurn * new Vector3(0f, trunk, 0f);
        }

        static float Blend(float deltaTime, float time) => 1f - Mathf.Exp(-deltaTime / time);
    }
}
