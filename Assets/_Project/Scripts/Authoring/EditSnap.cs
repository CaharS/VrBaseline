using UnityEngine;

namespace VrBaseline.Authoring
{
    // Turns what shaky hands do into tidy numbers. An object stays exactly as it was in every direction it was
    // not clearly moved, so moving a wall sideways neither lifts nor tilts it. A step that would end next to the
    // start counts as not moved as well, so snapping twice gives the same as snapping once.
    public static class EditSnap
    {
        public const float AngleStep = 15f;
        const float KeptAngle = 10f;
        const float KeptFactor = 0.05f;
        const float KeptPerMetre = 0.03f;
        // Seen from ten times as far, hands are ten times as rough.
        const float StepPerView = 0.025f;

        static readonly float[] s_Steps = { 0.05f, 0.1f, 0.25f, 0.5f, 1f, 2.5f };

        public static float StepFor(float viewScale)
        {
            for (int i = 0; i < s_Steps.Length; i++)
            {
                if (s_Steps[i] >= viewScale * StepPerView * 0.99f)
                    return s_Steps[i];
            }
            return s_Steps[s_Steps.Length - 1];
        }

        public static float Length(float length, float step) =>
            step > 0f ? Mathf.Max(step, Mathf.Round(length / step) * step) : length;

        public static float Factor(float factor, float longestSide, float step)
        {
            if (step <= 0f || longestSide <= 0f)
                return factor;
            float snapped = Length(longestSide * factor, step) / longestSide;
            return Mathf.Abs(factor - 1f) < KeptFactor || Mathf.Abs(snapped - 1f) < KeptFactor ? 1f : snapped;
        }

        public static Quaternion Rotation(Quaternion start, Quaternion now)
        {
            if (Quaternion.Angle(start, now) < KeptAngle)
                return start;
            Vector3 angles = now.eulerAngles;
            Quaternion snapped = Quaternion.Euler(Round(angles.x, AngleStep), Round(angles.y, AngleStep), Round(angles.z, AngleStep));
            return Quaternion.Angle(start, snapped) < KeptAngle ? start : snapped;
        }

        // A whole number at least: the head is never as steady as that.
        public static float Angle(float degrees, bool snaps) => Round(degrees, snaps ? AngleStep : 1f);

        // The lowest points are relative to the object's position. Heights snap by them, so things of any size
        // stand on the floor. The further away the object is, the more it takes to count as moved: a wrist
        // trembling by two degrees moves something three metres away by ten centimetres.
        public static Vector3 Position(Vector3 start, float startLowest, Vector3 now, float lowest, float step, float distance)
        {
            float kept = Mathf.Max(step * 0.5f, distance * KeptPerMetre);
            return new Vector3(
                KeepOrRound(start.x, now.x, step, kept),
                KeepOrRound(start.y + startLowest, now.y + lowest, step, kept) - lowest,
                KeepOrRound(start.z, now.z, step, kept));
        }

        static float KeepOrRound(float start, float now, float step, float kept)
        {
            float snapped = Round(now, step);
            return Mathf.Abs(now - start) < kept || Mathf.Abs(snapped - start) < kept ? start : snapped;
        }

        static float Round(float value, float step) => Mathf.Round(value / step) * step;
    }
}
