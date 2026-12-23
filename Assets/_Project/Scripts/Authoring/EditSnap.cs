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

        static readonly float[] s_Steps = { 0.01f, 0.02f, 0.05f, 0.1f, 0.25f, 0.5f, 1f, 2.5f };
        // The finer ones are only for who chooses them.
        const int FinestByItself = 2;

        // Until the player chooses another one.
        public static float StepFor(float viewScale)
        {
            for (int i = FinestByItself; i < s_Steps.Length; i++)
            {
                if (s_Steps[i] >= viewScale * StepPerView * 0.99f)
                    return s_Steps[i];
            }
            return s_Steps[s_Steps.Length - 1];
        }

        // The next finer (-1) or coarser (+1) one; the last one stays.
        public static float NextStep(float step, int direction)
        {
            int nearest = 0;
            for (int i = 1; i < s_Steps.Length; i++)
            {
                if (Mathf.Abs(s_Steps[i] - step) < Mathf.Abs(s_Steps[nearest] - step))
                    nearest = i;
            }
            return s_Steps[Mathf.Clamp(nearest + direction, 0, s_Steps.Length - 1)];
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

        // On one axis, from start: to the lines of the grid, but not before it is clearly moved.
        public static float Along(float start, float moved, float step) =>
            step > 0f ? KeepOrRound(start, start + moved, step, step * 0.5f) : start + moved;

        // The first line of the grid below (-1) or above (+1), or one so many lines further.
        public static float NextLine(float value, float step, int count)
        {
            const float almost = 0.001f;
            return ((count > 0 ? Mathf.Floor(value / step + almost) : Mathf.Ceil(value / step - almost)) + count) * step;
        }

        // How far below the position the lowest point is (negative), in a box along the axes of the rotation.
        public static float Lowest(in Bounds bounds, Quaternion rotation)
        {
            Vector3 up = Quaternion.Inverse(rotation) * Vector3.up;
            Vector3 extents = bounds.extents;
            return Vector3.Dot(up, bounds.center) - Mathf.Abs(up.x) * extents.x - Mathf.Abs(up.y) * extents.y - Mathf.Abs(up.z) * extents.z;
        }

        static float KeepOrRound(float start, float now, float step, float kept)
        {
            float snapped = Round(now, step);
            return Mathf.Abs(now - start) < kept || Mathf.Abs(snapped - start) < kept ? start : snapped;
        }

        static float Round(float value, float step) => Mathf.Round(value / step) * step;
    }
}
