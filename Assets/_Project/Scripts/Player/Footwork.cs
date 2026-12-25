using UnityEngine;

namespace VrBaseline.Player
{
    // Where the ankles are. Nothing tracks them: a foot stays where it stands until the body has moved or turned too
    // far away, and then steps after it, one foot at a time. While climbing they follow the hands. On a seat, and with
    // nothing below them, the feet go along with the rig instead. Everything is in the world, because the rig moves
    // over the ground.
    public class Footwork
    {
        // Looks for ground near the height of a point on the floor of the rig.
        public delegate bool GroundFinder(Vector3 at, out float height);

        struct Foot
        {
            public Vector3 Position;
            public Quaternion Turn;
            // While stepping: how far along, and from where to where.
            public bool Steps;
            public float Progress;
            public Vector3 From;
            public Quaternion FromTurn;
            public Vector3 To;
            public bool OnGround;
        }

        // All for a player of the usual size.
        const float HalfFeet = 0.1f;
        const float ToesOut = 8f;
        const float SitAhead = 0.4f;
        const float HangBack = 0.1f;
        // From the hip to the ankle of somebody lying on the air, with bent knees and pointed toes.
        static readonly Vector3 LyingAnkle = new Vector3(0.12f, 0.2f, -0.62f);
        const float LyingFoot = 185f;

        // A foot this far from where it belongs has to step. Sooner when the player has stood still for a while, to
        // stand properly, and when they are fast, or the first step would come too late.
        const float StepFrom = 0.17f;
        const float ShortStepFrom = 0.08f;
        const float TurnFrom = 40f;
        const float TurnFromAtRest = 20f;
        const float RestTime = 0.6f;
        const float RestSpeed = 0.1f;
        const float EasySpeed = 0.7f;
        const float HurriedSpeed = 2f;
        // Too far to wait for the other foot, and how much further that is for each metre a second.
        const float Furthest = 0.5f;
        const float FurthestBySpeed = 0.1f;
        const float LongestLead = 0.4f;

        const float FastSpeed = 3f;
        const float SlowStepTime = 0.3f;
        const float FastStepTime = 0.2f;
        // A step hurries when the foot that stands falls behind, as when the player sets off.
        const float HurryFrom = 0.25f;
        const float HurryMost = 0.5f;
        // From here on a step ends where it was heading, or the foot would slide over the ground.
        const float Committed = 0.7f;

        const float SpeedTime = 0.1f;
        const float CarryTime = 0.1f;
        const float Drag = 0.04f;
        const float MostDrag = 0.15f;
        // More than this in one picture is a teleport or a snap turn, not a walk.
        const float Jump = 0.5f;
        const float TurnJump = 10f;
        // Pulled up this far, the feet leave the ground and climb; lowered to this, they stand on it again.
        const float ClimbsFrom = 0.08f;
        const float StandsFrom = 0.03f;

        readonly GroundFinder _ground;
        readonly Foot[] _feet = new Foot[2];
        readonly ClimbingFeet _climbing = new ClimbingFeet();
        Pose _rig;
        Vector3 _lastWaist;
        Vector3 _velocity;
        float _still;
        bool _known;
        bool _stands;
        bool _climbs;

        public Footwork(GroundFinder ground) => _ground = ground;

        // Side: -1 left, 1 right.
        public Pose Ankle(float side)
        {
            Foot foot = _feet[side < 0f ? 0 : 1];
            return new Pose(foot.Position, foot.Turn);
        }

        // The next pose starts anew, without stepping there.
        public void Forget() => _known = false;

        // Seat floor: how high the floor in front of the seat is, in the space of the rig.
        public void Move(BodyEstimate body, Pose rig, LegSupport support, float seatFloor, float deltaTime, ClimbingHands hands = default)
        {
            Vector3 waist = rig.position + rig.rotation * body.Waist;
            bool jumped = _known && ((rig.position - _rig.position).sqrMagnitude > Jump * Jump || Quaternion.Angle(rig.rotation, _rig.rotation) > TurnJump);
            if (!_known)
                _velocity = Vector3.zero;
            else if (!jumped && deltaTime > 0f)
                _velocity = Vector3.Lerp(_velocity, (waist - _lastWaist) / deltaTime, Blend(deltaTime, SpeedTime));
            if (jumped)
                Carry(rig);

            bool climbs = support == LegSupport.Hands && !NearGround(body, rig);
            if (climbs)
                Climb(body, rig, hands, _known ? Blend(deltaTime, CarryTime) : 1f, deltaTime);
            else if (support == LegSupport.Seat || support == LegSupport.Nothing || !Stand(body, rig, deltaTime))
            {
                if (_known && !jumped)
                    Carry(rig);
                Hang(body, rig, support == LegSupport.Seat, seatFloor, _known ? Blend(deltaTime, CarryTime) : 1f);
            }
            _climbs = climbs;
            _known = true;
            _rig = rig;
            _lastWaist = waist;
        }

        // What the feet stand on has moved: turned around the origin of the world, then moved.
        public void Ride(Pose step)
        {
            if (!_known)
                return;
            _rig = new Pose(step.position + step.rotation * _rig.position, step.rotation * _rig.rotation);
            _lastWaist = step.position + step.rotation * _lastWaist;
            _velocity = step.rotation * _velocity;
            for (int i = 0; i < 2; i++)
            {
                ref Foot foot = ref _feet[i];
                foot.Position = step.position + step.rotation * foot.Position;
                foot.From = step.position + step.rotation * foot.From;
                foot.To = step.position + step.rotation * foot.To;
                // On a long ride the rounding of every frame adds up.
                foot.Turn = Quaternion.Normalize(step.rotation * foot.Turn);
                foot.FromTurn = Quaternion.Normalize(step.rotation * foot.FromTurn);
            }
            _climbing.Ride(step);
        }

        bool NearGround(BodyEstimate body, Pose rig)
        {
            Vector3 below = rig.position + rig.rotation * new Vector3(body.Neck.x, 0f, body.Neck.z);
            return _ground(below, out float height) && rig.position.y - height < (_climbs ? StandsFrom : ClimbsFrom);
        }

        void Climb(BodyEstimate body, Pose rig, ClimbingHands hands, float blend, float deltaTime)
        {
            _stands = false;
            if (!_climbs)
            {
                for (int i = 0; i < 2 && !_known; i++)
                    _feet[i].Position = rig.position + rig.rotation * (LegPose.HipOf(body, Side(i)) + new Vector3(0f, -LegPose.Length * body.Size, 0f));
                _climbing.Begin(_feet[0].Position, _feet[1].Position);
            }
            _climbing.Move(body, rig, hands, deltaTime);
            Quaternion toRig = Quaternion.Inverse(rig.rotation);
            for (int i = 0; i < 2; i++)
            {
                ref Foot foot = ref _feet[i];
                Vector3 at = _climbing.Ankle(Side(i));
                if (_ground(new Vector3(at.x, rig.position.y, at.z), out float height))
                    at.y = Mathf.Max(at.y, height + LegPose.AnkleHeight * body.Size);
                foot.Position = at;
                foot.Turn = Quaternion.Slerp(foot.Turn, rig.rotation * ClimbingFeet.TurnOf(body, Side(i), toRig * (at - rig.position)), blend);
                foot.Steps = foot.OnGround = false;
            }
        }

        // Keeps the feet where they are as seen from the rig.
        void Carry(Pose rig)
        {
            Quaternion turn = rig.rotation * Quaternion.Inverse(_rig.rotation);
            for (int i = 0; i < 2; i++)
            {
                ref Foot foot = ref _feet[i];
                foot.Position = rig.position + turn * (foot.Position - _rig.position);
                foot.From = rig.position + turn * (foot.From - _rig.position);
                foot.To = rig.position + turn * (foot.To - _rig.position);
                foot.Turn = turn * foot.Turn;
                foot.FromTurn = turn * foot.FromTurn;
            }
        }

        // False when there is no ground to stand on.
        bool Stand(BodyEstimate body, Pose rig, float deltaTime)
        {
            if (!_known || !_stands)
                return Land(body, rig);

            var level = new Vector3(_velocity.x, 0f, _velocity.z);
            float speed = level.magnitude;
            float fast = Mathf.Clamp01(speed / FastSpeed);
            _still = speed < RestSpeed ? _still + deltaTime : 0f;
            for (int i = 0; i < 2; i++)
            {
                if (_feet[i].Steps)
                    Advance(i, body, rig, level, fast, deltaTime);
                else
                    _feet[i].OnGround = Settle(ref _feet[i], body, rig);
            }

            int next = Next(body, rig, speed, out bool urgent);
            if (next >= 0 && (urgent || !_feet[1 - next].Steps))
                Begin(ref _feet[next]);
            _stands = _feet[0].Steps || _feet[1].Steps || _feet[0].OnGround || _feet[1].OnGround;
            return _stands;
        }

        // The first contact: at once when nothing is known yet, otherwise with a step of both feet.
        bool Land(BodyEstimate body, Pose rig)
        {
            bool left = FindPlace(0, body, rig, Vector3.zero, out Vector3 leftAt);
            bool right = FindPlace(1, body, rig, Vector3.zero, out Vector3 rightAt);
            if (!left && !right)
                return false;
            _stands = true;
            _still = 0f;
            for (int i = 0; i < 2; i++)
            {
                ref Foot foot = ref _feet[i];
                foot.To = i == 0 ? leftAt : rightAt;
                if (_known)
                {
                    Begin(ref foot);
                    continue;
                }
                foot.Position = foot.To;
                foot.Turn = TurnAtHome(i, body, rig);
                foot.OnGround = i == 0 ? left : right;
                foot.Steps = false;
            }
            return true;
        }

        // The ground itself may move up and down.
        bool Settle(ref Foot foot, BodyEstimate body, Pose rig)
        {
            if (!_ground(new Vector3(foot.Position.x, rig.position.y, foot.Position.z), out float height))
                return false;
            foot.Position.y = height + LegPose.AnkleHeight * body.Size;
            return true;
        }

        static void Begin(ref Foot foot)
        {
            foot.Steps = true;
            foot.Progress = 0f;
            foot.From = foot.Position;
            foot.FromTurn = foot.Turn;
        }

        void Advance(int i, BodyEstimate body, Pose rig, Vector3 velocity, float fast, float deltaTime)
        {
            ref Foot foot = ref _feet[i];
            float time = Mathf.Lerp(SlowStepTime, FastStepTime, fast) * Mathf.Lerp(1f, 0.6f, Mathf.InverseLerp(HurryFrom, HurryMost, Off(1 - i, body, rig).magnitude / body.Size));
            foot.Progress = Mathf.Min(1f, foot.Progress + deltaTime / time);
            if (foot.Progress < Committed || deltaTime >= time * (1f - Committed))
            {
                // Lands as far ahead as it will be behind when it is lifted again.
                Vector3 lead = velocity * ((1f - foot.Progress + 0.5f) * time);
                foot.OnGround = FindPlace(i, body, rig, Vector3.ClampMagnitude(lead, LongestLead * body.Size), out foot.To);
            }

            float along = Mathf.SmoothStep(0f, 1f, foot.Progress);
            Quaternion turn = Quaternion.Slerp(foot.FromTurn, TurnAtHome(i, body, rig), along);
            float far = Mathf.Clamp01(Vector3.Distance(foot.From, foot.To) / 0.3f);
            float lift = Mathf.Lerp(0.02f, Mathf.Lerp(0.06f, 0.11f, fast), far) * body.Size;
            foot.Position = Vector3.Lerp(foot.From, foot.To, along) + new Vector3(0f, lift * Mathf.Sin(Mathf.PI * foot.Progress), 0f);
            // The heel leaves first and lands first; walking backwards it is the other way round.
            float ahead = Vector3.Dot(velocity, turn * Vector3.forward) / FastSpeed;
            foot.Turn = turn * Quaternion.Euler(30f * Mathf.Clamp(ahead * 1.5f, -0.5f, 1f) * Mathf.Sin(2f * Mathf.PI * foot.Progress), 0f, 0f);
            if (foot.Progress >= 1f)
                foot.Steps = false;
        }

        // The standing foot that is furthest off, or -1 when both are fine.
        int Next(BodyEstimate body, Pose rig, float speed, out bool urgent)
        {
            bool rests = _still > RestTime;
            float distance = Mathf.Lerp(StepFrom, ShortStepFrom, rests ? 1f : Mathf.InverseLerp(EasySpeed, HurriedSpeed, speed)) * body.Size;
            float angle = rests ? TurnFromAtRest : TurnFrom;
            Vector3 right = rig.rotation * body.HipFacing * Vector3.right;
            int next = -1;
            float most = 1f;
            urgent = false;
            for (int i = 0; i < 2; i++)
            {
                if (_feet[i].Steps)
                    continue;
                Vector3 off = Off(i, body, rig);
                float far = off.magnitude;
                float need = Mathf.Max(far / distance, Quaternion.Angle(_feet[i].Turn, TurnAtHome(i, body, rig)) / angle);
                // To the side, the foot on that side goes first, so the legs do not cross.
                if (need > 1f)
                    need += 0.2f * Vector3.Dot(off, right) * Side(i) / Mathf.Max(far, 0.001f);
                if (need <= most)
                    continue;
                most = need;
                next = i;
                urgent = far > (Furthest + FurthestBySpeed * speed) * body.Size;
            }
            return next;
        }

        // Where a foot can stand. At an edge it moves towards the middle, and then does not go ahead.
        bool FindPlace(int i, BodyEstimate body, Pose rig, Vector3 lead, out Vector3 at)
        {
            Vector3 home = Home(i, body, rig);
            Vector3 inwards = rig.rotation * body.HipFacing * new Vector3(-Side(i) * HalfFeet * 0.8f * body.Size, 0f, 0f);
            bool found = Find(home + lead, body, out at) || Find(home + lead + inwards, body, out at)
                || Find(home, body, out at) || Find(home + inwards, body, out at);
            if (!found)
                at = home + new Vector3(0f, LegPose.AnkleHeight * body.Size, 0f);
            return found;
        }

        bool Find(Vector3 floor, BodyEstimate body, out Vector3 ankle)
        {
            bool found = _ground(floor, out float height);
            ankle = new Vector3(floor.x, height + LegPose.AnkleHeight * body.Size, floor.z);
            return found;
        }

        // The way from a foot to where it belongs, over the ground.
        Vector3 Off(int i, BodyEstimate body, Pose rig)
        {
            Vector3 off = Home(i, body, rig) - _feet[i].Position;
            off.y = 0f;
            return off;
        }

        // On the floor of the rig, below the middle between neck and hips: that is where a bent body has its weight.
        static Vector3 Home(int i, BodyEstimate body, Pose rig)
        {
            Vector3 home = (body.Waist + body.Neck) * 0.5f + body.HipFacing * new Vector3(Side(i) * HalfFeet, 0f, SitAhead * body.Sitting) * body.Size;
            home.y = 0f;
            return rig.position + rig.rotation * home;
        }

        static Quaternion TurnAtHome(int i, BodyEstimate body, Pose rig) => rig.rotation * body.HipFacing * Quaternion.Euler(0f, Side(i) * ToesOut, 0f);

        void Hang(BodyEstimate body, Pose rig, bool seated, float seatFloor, float blend)
        {
            _stands = false;
            Quaternion toRig = Quaternion.Inverse(rig.rotation);
            for (int i = 0; i < 2; i++)
            {
                float side = Side(i);
                Vector3 hip = LegPose.HipOf(body, side);
                Vector3 at;
                Quaternion turn = body.HipFacing * Quaternion.Euler(0f, side * ToesOut, 0f);
                if (seated)
                {
                    // Wherever the player leans, the legs stay on the seat.
                    hip += body.SeatWaist - body.Waist;
                    at = hip + body.HipFacing * new Vector3(side * 0.02f, 0f, SitAhead) * body.Size;
                    // On a high seat they do not reach the floor.
                    at.y = Mathf.Max(seatFloor + LegPose.AnkleHeight * body.Size, hip.y - LegPose.Shin * body.Size);
                }
                else
                {
                    at = hip + body.HipFacing * new Vector3(side * 0.02f, -0.95f * LegPose.Length, -HangBack) * body.Size
                        - Vector3.ClampMagnitude(toRig * new Vector3(_velocity.x, 0f, _velocity.z) * Drag, MostDrag)
                        - new Vector3(0f, Mathf.Clamp(_velocity.y * Drag, -MostDrag, MostDrag), 0f);
                    at = Vector3.Lerp(at, hip + body.HipFacing * new Vector3(side * LyingAnkle.x, LyingAnkle.y, LyingAnkle.z) * body.Size, body.Lying);
                    turn *= Quaternion.Euler(Mathf.Lerp(35f, LyingFoot, body.Lying), 0f, 0f);
                }
                ref Foot foot = ref _feet[i];
                foot.Position = Vector3.Lerp(foot.Position, rig.position + rig.rotation * at, blend);
                foot.Turn = Quaternion.Slerp(foot.Turn, rig.rotation * turn, blend);
                foot.Steps = foot.OnGround = false;
            }
        }

        static float Side(int i) => i == 0 ? -1f : 1f;

        static float Blend(float deltaTime, float time) => 1f - Mathf.Exp(-deltaTime / time);
    }
}
