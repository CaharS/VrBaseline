using UnityEngine;

namespace VrBaseline.Player
{
    // Guesses where the body is. Only the head and the hands are tracked: the trunk hangs below the neck and leans
    // when the player crouches. It turns at once with what the head and both hands do together, slowly after where
    // they point, and faster when the player also walks there. On a seat of the game the hips and legs belong to the
    // seat. Everything is in the rig's own space, with the floor at 0.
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

        // Eyes below this belong to somebody who sits, as far as anyone can tell without measuring.
        const float LowestEyes = 1.35f;
        const float HighestEyes = 2.05f;
        const float GrowTime = 3f;
        const float ShrinkTime = 20f;
        const float StillUpright = 0.88f;

        // Whoever stays low while looking ahead is not bending down but sitting, with a straight back again.
        const float SettleTime = 4f;
        // How high the eyes of somebody on a chair are at rest, as a share of their standing height.
        const float SittingEyes = 0.8f;
        const float PerchingEyes = 0.87f;

        const float LowestWaist = 0.35f;
        const float MostLean = 55f;
        const float LeanPerDrop = 110f;
        // The belt tilts along with the chest, but less.
        const float WaistShareOfLean = 0.4f;
        // Lying on the air: face down, with the chest a little higher than the hips.
        const float LyingLean = 80f;
        const float LyingHips = 95f;

        const float SteepLook = 0.7f;
        const float LookingDown = -0.5f;
        const float FreeYaw = 15f;
        const float FreeYawLookingDown = 60f;
        const float FreeYawWhenSure = 3f;
        const float TurnTime = 0.2f;
        const float HandPull = 0.5f;
        const float HandsAcross = 0.8f;
        const float MostSkewed = 0.6f;
        // Turns are compared over about this long, so one shaky picture does not matter.
        const float RateTime = 0.05f;

        // Whoever walks where they look, or backwards away from it, has the body in line with that. Sidesteps say nothing.
        const float WalkFrom = 0.2f;
        const float WalkSure = 0.5f;
        const float WalksAside = 0.6f;
        const float WalksAhead = 0.9f;
        const float WalkPull = 2f;
        const float WalkOverHands = 0.7f;
        const float WalkSureLookingDown = 0.6f;
        const float WalkTurnTime = 0.1f;
        const float RideTime = 0.05f;
        // Within the room it takes longer to tell a step from a lean.
        const float StrideTime = 0.25f;
        const float FastestStride = 3f;

        // How far the chest turns on the hips, and how much longer or shorter a sitting back gets before the hips move.
        const float MostTwist = 65f;
        const float BackGives = 0.05f;

        // From the eyes to the joint the head nods on, so nodding does not move the body.
        static readonly Vector3 EyesToNeck = new Vector3(0f, -0.12f, -0.09f);
        const float SpineBeforeNeck = 0.03f;
        // The neck does part of a nod, so its top goes ahead of the trunk.
        const float NeckShareOfNod = 0.4f;

        float _yaw;
        bool _known;
        // As measured; 0 while it is only guessed.
        float _measuredArm;
        // How high the neck is when the back is straight.
        float _restingNeck;
        Quaternion _lastHeadTurn;
        Vector3 _lastNeck;
        TrackedHand _left;
        TrackedHand _right;
        float _headRate;
        Vector3 _ride;
        Vector3 _stride;
        bool _moved;
        // What the last pose was raised by.
        float _raised;

        // How high the eyes are when the player stands up straight.
        public float StandingEyes { get; private set; } = UsualEyes;
        public float Size => StandingEyes / UsualEyes;
        // From the shoulder joint to the wrist.
        public float ArmLength => _measuredArm > 0f ? _measuredArm : ArmPose.UsualLength * Size;
        // On a seat of the game: where the eyes of somebody who sits upright are, and where the seat looks.
        public Pose? Seat { get; set; }
        // How high the player stands above the floor of the rig: on a step in their own room.
        public float Floor { get; set; }
        // 0 upright, 1 lying face down on the air. The real player goes on standing, so only the looks change.
        public float Lying { get; set; }
        // Where the chest points.
        public Quaternion Facing { get; private set; } = Quaternion.identity;
        // Where the hips and legs point.
        public Quaternion HipFacing => Seat?.rotation ?? Facing;
        public Quaternion ChestTurn { get; private set; } = Quaternion.identity;
        public Quaternion WaistTurn { get; private set; } = Quaternion.identity;
        public Vector3 Neck { get; private set; }
        // Middle of the line between the shoulders.
        public Vector3 Shoulders { get; private set; }
        public Vector3 Waist { get; private set; }
        // Where the waist belongs while sitting upright on the seat.
        public Vector3 SeatWaist => Seat.HasValue
            ? Seat.Value.position + Seat.Value.rotation * (EyesToNeck + new Vector3(0f, 0f, SpineBeforeNeck)) - new Vector3(0f, (WaistToShoulders + ShouldersToNeck) * Size, 0f)
            : Waist;
        // 0 standing or bending down, 1 sitting on something real.
        public float Sitting => Mathf.InverseLerp(PerchingEyes, SittingEyes, (_restingNeck - EyesToNeck.y) / StandingEyes);

        // Rotations as the controllers report them. Ride: how fast the rig itself walks over the ground.
        public void Move(Vector3 head, Quaternion headTurn, Vector3 leftHand, Quaternion leftTurn, Vector3 rightHand, Quaternion rightTurn, float deltaTime, Vector3 ride = default)
        {
            // Everything is worked out as if the player stood on the floor of the rig.
            Raise(-_raised);
            head.y -= Floor;
            leftHand.y -= Floor;
            rightHand.y -= Floor;
            Neck = NeckOf(head, headTurn);
            // Not from the eyes themselves: they sink with every look at the floor.
            Guess(EyesAbove(Neck), deltaTime);
            Walk(ride, deltaTime);
            TurnAlong(headTurn, leftHand, leftTurn, rightHand, rightTurn, deltaTime);
            Turn(headTurn, leftHand, rightHand, deltaTime);
            Settle(headTurn, deltaTime);
            if (Seat.HasValue)
                Sit(Seat.Value.rotation, headTurn);
            else
                Bend(headTurn);
            _raised = Floor;
            Raise(Floor);
        }

        void Raise(float by)
        {
            var up = new Vector3(0f, by, 0f);
            Neck += up;
            Shoulders += up;
            Waist += up;
        }

        public static Vector3 NeckOf(Vector3 head, Quaternion headTurn) => head + headTurn * EyesToNeck;

        // How high the eyes are when they look straight ahead.
        public static float EyesAbove(Vector3 neck) => neck.y - EyesToNeck.y;

        public void SetSize(float standingEyes, float armLength)
        {
            StandingEyes = standingEyes;
            _measuredArm = armLength;
        }

        // Back to guessing, from the next pose on.
        public void ForgetSize()
        {
            _measuredArm = 0f;
            _known = false;
        }

        // Side: -1 left, 1 right.
        public Vector3 Shoulder(float side) => Shoulders + ChestTurn * new Vector3(side * HalfShoulders, -JointBelowShoulders, 0f) * Size;

        // Where it is while the player stands up straight.
        public Vector3 StandingShoulder(float side) =>
            Neck + Facing * new Vector3(side * HalfShoulders * Size, -(ShouldersToNeck + JointBelowShoulders) * Size, SpineBeforeNeck);

        public Vector3 Foot(float side)
        {
            Vector3 foot = Neck + Facing * new Vector3(side * HalfFeet, 0f, 0f);
            foot.y = Floor;
            return foot;
        }

        // Rises to the height the player stands at. A headset lifted over the head for a moment, or handed to
        // somebody shorter, wears off again.
        void Guess(float eyes, float deltaTime)
        {
            if (_measuredArm > 0f)
                return;
            float height = Mathf.Clamp(eyes, LowestEyes, HighestEyes);
            if (!_known)
            {
                // Before the first tracked pose the head lies on the floor.
                if (eyes < 0.3f)
                    return;
                _known = true;
                StandingEyes = eyes < LowestEyes ? UsualEyes : height;
            }
            else if (height > StandingEyes)
                StandingEyes = Mathf.Lerp(StandingEyes, height, Blend(deltaTime, GrowTime));
            else if (eyes > StandingEyes * StillUpright)
                StandingEyes = Mathf.Lerp(StandingEyes, height, Blend(deltaTime, ShrinkTime));
        }

        void Walk(Vector3 ride, float deltaTime)
        {
            if (!_moved || deltaTime <= 0f)
                return;
            _ride = Vector3.Lerp(_ride, ride, Blend(deltaTime, RideTime));
            Vector3 stride = Vector3.ClampMagnitude((Neck - _lastNeck) / deltaTime, FastestStride);
            _stride = Vector3.Lerp(_stride, Seat.HasValue ? Vector3.zero : stride, Blend(deltaTime, StrideTime));
        }

        // On a swivel chair, or stepping around, head and hands turn together and so does the body between them.
        void TurnAlong(Quaternion headTurn, Vector3 leftHand, Quaternion leftTurn, Vector3 rightHand, Quaternion rightTurn, float deltaTime)
        {
            if (_moved && deltaTime > 0f)
            {
                float blend = Blend(deltaTime, RateTime);
                _headRate = Mathf.Lerp(_headRate, Twist(_lastHeadTurn, headTurn) / deltaTime, blend);
                float hands = Shared(_left.Rate(_lastNeck, Neck, leftHand, leftTurn, deltaTime, blend),
                    _right.Rate(_lastNeck, Neck, rightHand, rightTurn, deltaTime, blend));
                _yaw = Mathf.Repeat(_yaw + Shared(_headRate, hands) * deltaTime, 360f);
                Facing = Quaternion.Euler(0f, _yaw, 0f);
            }
            _moved = true;
            _lastHeadTurn = headTurn;
            _lastNeck = Neck;
            _left.Remember(leftHand, leftTurn);
            _right.Remember(rightHand, rightTurn);
        }

        // Of two turns, the part both make. When they are nearly alike, the difference is only how steady each is.
        static float Shared(float a, float b)
        {
            if (a * b <= 0f)
                return 0f;
            float low = Mathf.Min(Mathf.Abs(a), Mathf.Abs(b));
            float high = Mathf.Max(Mathf.Abs(a), Mathf.Abs(b));
            return Mathf.Sign(a) * Mathf.Lerp(low, (low + high) * 0.5f, Mathf.InverseLerp(0.4f, 0.8f, low / high));
        }

        // How far it turned about the vertical, in degrees.
        static float Twist(Quaternion from, Quaternion to)
        {
            Quaternion turn = to * Quaternion.Inverse(from);
            return Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(turn.y, turn.w) * Mathf.Rad2Deg);
        }

        void Turn(Quaternion headTurn, Vector3 leftHand, Vector3 rightHand, float deltaTime)
        {
            Vector3 look = headTurn * Vector3.forward;
            // Looking steeply up or down the forward direction turns unreliable; the top of the head takes over.
            Vector3 ahead = look.y < -SteepLook ? headTurn * Vector3.up : look.y > SteepLook ? headTurn * Vector3.down : look;
            ahead.y = 0f;
            if (ahead.sqrMagnitude < 0.0001f)
                return;
            ahead.Normalize();
            Vector3 front = Front(leftHand, rightHand);
            float sure = Mathf.Clamp01(front.magnitude) * Mathf.InverseLerp(20f, 5f, Vector3.Angle(ahead, front));

            Vector3 way = _ride + _stride;
            way.y = 0f;
            float speed = way.magnitude;
            float along = speed > 0.01f ? Vector3.Dot(way, ahead) / speed : 0f;
            float walks = Mathf.InverseLerp(WalkFrom, WalkSure, speed) * Mathf.InverseLerp(WalksAside, WalksAhead, Mathf.Abs(along));
            if (walks > 0f)
                ahead += way * (Mathf.Sign(along) * WalkPull * walks / speed);
            ahead += front * (HandsAcross * (1f - WalkOverHands * walks)) + Pull(leftHand) + Pull(rightHand);

            float away = Mathf.DeltaAngle(_yaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
            // Looking down for something on the hip must not turn the hip away.
            bool down = look.y < LookingDown;
            float free = Mathf.Lerp(down ? FreeYawLookingDown : FreeYaw, FreeYawWhenSure, Mathf.Max(sure, down ? walks * WalkSureLookingDown : walks));
            float past = Mathf.Abs(away) - free;
            if (past > 0f)
                _yaw = Mathf.Repeat(_yaw + Mathf.Sign(away) * past * Blend(deltaTime, Mathf.Lerp(TurnTime, WalkTurnTime, walks)), 360f);
            Facing = Quaternion.Euler(0f, _yaw, 0f);
        }

        // The body faces across the line between the hands. As long as 1 when that is certain; shorter when the
        // hands are close together or one reaches further ahead than the other.
        Vector3 Front(Vector3 leftHand, Vector3 rightHand)
        {
            Vector3 across = rightHand - leftHand;
            across.y = 0f;
            float apart = across.magnitude;
            var front = new Vector3(-across.z, 0f, across.x);
            Vector3 facing = Facing * Vector3.forward;
            if (apart < 0.01f || Vector3.Dot(front, facing) < 0f)
                return Vector3.zero;
            float even = Mathf.Clamp01(1f - Mathf.Abs(Vector3.Dot(across, facing)) / MostSkewed);
            return front / apart * (even * Mathf.InverseLerp(0.15f, 0.35f, apart));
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

        // Somebody who bends down to look at something stays bent, or the hips would come forward under them.
        void Settle(Quaternion headTurn, float deltaTime)
        {
            float neck = Mathf.Min(Neck.y, StandingEyes + EyesToNeck.y);
            if (neck > _restingNeck)
                _restingNeck = neck;
            else if ((headTurn * Vector3.forward).y > LookingDown)
                _restingNeck = Mathf.Lerp(_restingNeck, neck, Blend(deltaTime, SettleTime));
        }

        // Crouching is partly bending forward, and the lower the head the more of it.
        void Bend(Quaternion headTurn)
        {
            float trunk = WaistToShoulders * Size;
            float neck = ShouldersToNeck * Size;
            float drop = Mathf.Max(0f, _restingNeck - Neck.y - 0.03f);
            float lean = Mathf.Min(MostLean, drop / StandingEyes * LeanPerDrop);
            float lowest = Mathf.Acos(Mathf.Clamp01((Neck.y - LowestWaist) / (trunk + neck))) * Mathf.Rad2Deg;
            ChestTurn = Facing * Quaternion.Euler(Mathf.Lerp(Mathf.Max(lean, lowest), LyingLean, Lying), 0f, 0f);
            WaistTurn = Quaternion.Slerp(Quaternion.Slerp(Facing, ChestTurn, WaistShareOfLean), Facing * Quaternion.Euler(LyingHips, 0f, 0f), Lying);
            Shoulders = ShouldersBelow(headTurn, ChestTurn);
            Waist = Shoulders - ChestTurn * new Vector3(0f, trunk, 0f);
        }

        Vector3 ShouldersBelow(Quaternion headTurn, Quaternion chestTurn)
        {
            float nod = Mathf.Asin(Mathf.Clamp(-(headTurn * Vector3.forward).y, -1f, 1f)) * Mathf.Rad2Deg * NeckShareOfNod;
            return Neck + Facing * new Vector3(0f, 0f, SpineBeforeNeck) - chestTurn * Quaternion.Euler(nod, 0f, 0f) * new Vector3(0f, ShouldersToNeck * Size, 0f);
        }

        // The hips stay on the seat, and the back leans and turns on them to where the head is. Only a player who
        // moves further than a back reaches takes the hips along.
        void Sit(Quaternion seat, Quaternion headTurn)
        {
            float seatYaw = seat.eulerAngles.y;
            Facing = Quaternion.Euler(0f, seatYaw + Mathf.Clamp(Mathf.DeltaAngle(seatYaw, _yaw), -MostTwist, MostTwist), 0f);
            Vector3 shoulders = ShouldersBelow(headTurn, Facing);
            Vector3 waist = SeatWaist;
            float trunk = WaistToShoulders * Size;
            float longest = trunk + BackGives * Size;
            float shortest = trunk - BackGives * Size;
            Vector3 back = shoulders - waist;
            // Over the seat as long as that is enough, then off it. The higher the head the less it may be aside, and
            // that ends gently, or the hips would jump below it.
            var aside = new Vector3(back.x, 0f, back.z);
            float height = Mathf.Min(back.y, longest);
            float missing = longest - height;
            float reach = Mathf.Min(4f * missing, Mathf.Sqrt(missing * Mathf.Max(0f, longest + height)));
            back = Vector3.ClampMagnitude(aside, reach) + new Vector3(0f, height, 0f);
            float length = back.magnitude;
            if (length < shortest)
                back = length > 0.01f ? back * (shortest / length) : new Vector3(0f, shortest, 0f);
            Waist = shoulders - back;
            Vector3 up = back.normalized;
            WaistTurn = seat;
            ChestTurn = Quaternion.FromToRotation(Vector3.up, up) * Facing;
            Shoulders = Waist + up * trunk;
        }

        static float Blend(float deltaTime, float time) => 1f - Mathf.Exp(-deltaTime / time);

        struct TrackedHand
        {
            Vector3 _position;
            Quaternion _turn;
            float _wristRate;
            float _aroundRate;

            public void Remember(Vector3 position, Quaternion turn)
            {
                _position = position;
                _turn = turn;
            }

            // Degrees a second: what the hand turns itself and also moves around the neck.
            public float Rate(Vector3 lastNeck, Vector3 neck, Vector3 position, Quaternion turn, float deltaTime, float blend)
            {
                Vector3 before = _position - lastNeck;
                Vector3 now = position - neck;
                before.y = now.y = 0f;
                _wristRate = Mathf.Lerp(_wristRate, Twist(_turn, turn) / deltaTime, blend);
                _aroundRate = Mathf.Lerp(_aroundRate, Vector3.SignedAngle(before, now, Vector3.up) / deltaTime, blend);
                return Shared(_wristRate, _aroundRate);
            }
        }
    }
}
