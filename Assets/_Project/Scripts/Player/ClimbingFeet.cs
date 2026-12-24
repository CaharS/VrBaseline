using UnityEngine;

namespace VrBaseline.Player
{
    // Where the feet are while the hands carry the player. A foot climbs with the hand on the other side: it rises and
    // sinks while that hand looks for its next hold, and stands still in the world once the hand holds on. Sideways it
    // goes with the hand above it. A foot that the body leaves behind waits a little for its hand to go on, and then
    // steps by itself.
    public class ClimbingFeet
    {
        struct Foot
        {
            public Vector3 At;
            // While the hand that lifts it is free: where that hand was when it let go, and how far off the foot was.
            public bool Follows;
            public float LetGoAt;
            public float Off;
            // How long the body has been too far away.
            public float Late;
            public bool Steps;
            public float Progress;
            public Vector3 From;
            public float StepHeight;
        }

        // All for a player of the usual size, and seen from the hip. A hand this low leaves its foot on a long leg, and
        // one this high lifts it as far as it goes.
        const float LowHand = 0.3f;
        const float HighHand = 0.95f;
        const float LowFoot = -0.7f;
        const float HighFoot = -0.3f;
        // What was off when the hand let go is gone after the hand has moved this far.
        const float OffFades = 0.35f;

        // Beyond the length of the leg, and these, a standing foot has to step.
        const float TooHigh = -0.22f;
        const float TooFarAside = 0.25f;
        const float TooFarAhead = 0.3f;
        const float UpTo = -0.42f;
        const float DownTo = -0.66f;
        const float Patience = 0.5f;
        // Waits for nothing any more.
        const float MuchTooFar = 1.05f;
        const float MuchTooHigh = -0.12f;

        const float HalfFeet = 0.1f;
        const float HalfHands = 0.2f;
        const float SidewaysShare = 0.5f;
        const float MostInwards = 0.06f;
        const float MostOutwards = 0.25f;
        // Ankles are this far before the hold, so the toes reach it.
        const float ToesToHold = 0.15f;
        const float Nearest = 0.05f;
        const float Furthest = 0.3f;

        const float FollowTime = 0.08f;
        const float StepTime = 0.28f;
        const float StepBack = 0.07f;
        const float ToesOut = 8f;
        const float ToesDown = 25f;

        readonly Foot[] _feet = new Foot[2];

        // Side: -1 left, 1 right. In the world.
        public Vector3 Ankle(float side) => _feet[side < 0f ? 0 : 1].At;

        // From where the feet are now.
        public void Begin(Vector3 left, Vector3 right)
        {
            _feet[0] = new Foot { At = left };
            _feet[1] = new Foot { At = right };
        }

        public void Ride(Pose step)
        {
            for (int i = 0; i < _feet.Length; i++)
            {
                _feet[i].At = step.position + step.rotation * _feet[i].At;
                _feet[i].From = step.position + step.rotation * _feet[i].From;
            }
        }

        public void Move(BodyEstimate body, Pose rig, ClimbingHands hands, float deltaTime)
        {
            Quaternion toBody = Quaternion.Inverse(body.HipFacing);
            float ahead = Ahead(body, toBody, hands);
            for (int i = 0; i < 2; i++)
            {
                ref Foot foot = ref _feet[i];
                float side = Side(i);
                Vector3 hip = LegPose.HipOf(body, side);
                Vector3 at = toBody * (Quaternion.Inverse(rig.rotation) * (foot.At - rig.position) - hip) / body.Size;
                float lifting = (hands.At(-side).y - hip.y) / body.Size;
                float aside = Aside(side, (toBody * (hands.At(side) - body.Neck)).x / body.Size);

                bool follows = !hands.Holds(-side);
                if (follows != foot.Follows)
                {
                    // Goes on from where the leg has it, which is not where it stood when that is out of reach.
                    at = follows ? Vector3.ClampMagnitude(at, LegPose.Length) : at;
                    foot.LetGoAt = lifting;
                    foot.Off = at.y - HeightFor(lifting);
                    foot.Follows = follows;
                    foot.Steps = false;
                }

                bool late = IsLate(at, aside, ahead, follows);
                foot.Late = late ? foot.Late + deltaTime : 0f;
                ref Foot other = ref _feet[1 - i];
                if (late && !foot.Steps && (at.magnitude > MuchTooFar || at.y > MuchTooHigh || !other.Steps && (foot.Late > Patience || other.Late > 0f)))
                {
                    foot.Steps = true;
                    foot.Progress = 0f;
                    foot.From = Vector3.ClampMagnitude(at, LegPose.Length);
                    foot.StepHeight = at.y > TooHigh ? DownTo : at.magnitude > LegPose.Length ? UpTo : at.y;
                }

                float height = follows ? FollowedHeight(foot, lifting) : at.y;
                if (foot.Steps)
                {
                    foot.Progress = Mathf.Min(1f, foot.Progress + deltaTime / StepTime);
                    var to = new Vector3(aside, follows ? height : foot.StepHeight, ahead);
                    at = Vector3.Lerp(foot.From, to, Mathf.SmoothStep(0f, 1f, foot.Progress)) - new Vector3(0f, 0f, StepBack * Mathf.Sin(Mathf.PI * foot.Progress));
                    foot.Steps = foot.Progress < 1f;
                    foot.Late = 0f;
                }
                else
                {
                    float blend = 1f - Mathf.Exp(-deltaTime / FollowTime);
                    if (follows)
                        at = new Vector3(at.x, Mathf.Lerp(at.y, height, blend), Mathf.Lerp(at.z, ahead, blend));
                    if (!hands.Holds(side))
                        at.x = Mathf.Lerp(at.x, aside, blend);
                }
                foot.At = rig.position + rig.rotation * (hip + body.HipFacing * at * body.Size);
            }
        }

        // Level when the knee is bent; the toes of a long leg point down.
        public static Quaternion TurnOf(BodyEstimate body, float side, Vector3 ankle)
        {
            float height = (ankle.y - LegPose.HipOf(body, side).y) / body.Size;
            return body.HipFacing * Quaternion.Euler(ToesDown * Mathf.InverseLerp(UpTo, LowFoot, height), side * ToesOut, 0f);
        }

        static bool IsLate(Vector3 at, float aside, float ahead, bool follows) =>
            !follows && (at.magnitude > LegPose.Length || at.y > TooHigh) || Mathf.Abs(at.x - aside) > TooFarAside || Mathf.Abs(at.z - ahead) > TooFarAhead;

        static float HeightFor(float hand) => Mathf.Lerp(LowFoot, HighFoot, Mathf.InverseLerp(LowHand, HighHand, hand));

        // Rises only with a rising hand and sinks only with a sinking one, whatever was off at first.
        static float FollowedHeight(in Foot foot, float hand)
        {
            float start = HeightFor(foot.LetGoAt) + foot.Off;
            float height = HeightFor(hand) + foot.Off * Mathf.Clamp01(1f - Mathf.Abs(hand - foot.LetGoAt) / OffFades);
            return hand > foot.LetGoAt ? Mathf.Max(start, height) : Mathf.Min(start, height);
        }

        // Seen from the hip, which is nearly as far out as the foot belongs.
        static float Aside(float side, float hand) =>
            side * (HalfFeet - LegPose.HalfHips + Mathf.Clamp((side * hand - HalfHands) * SidewaysShare, -MostInwards, MostOutwards));

        // How far ahead of the hips the feet are: at what the hands hold.
        static float Ahead(BodyEstimate body, Quaternion toBody, ClimbingHands hands)
        {
            float total = 0f;
            int count = 0;
            for (int i = 0; i < 2; i++)
            {
                if (!hands.Holds(Side(i)))
                    continue;
                total += (toBody * (hands.At(Side(i)) - body.Waist)).z / body.Size;
                count++;
            }
            return count > 0 ? Mathf.Clamp(total / count - ToesToHold, Nearest, Furthest) : Nearest;
        }

        static float Side(int i) => i == 0 ? -1f : 1f;
    }
}
