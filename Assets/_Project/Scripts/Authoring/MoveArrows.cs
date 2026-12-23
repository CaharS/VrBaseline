using UnityEngine;

namespace VrBaseline.Authoring
{
    // Three arrows from the object's own zero point along the axes of the world. They look equally large from
    // anywhere. Sizes are those of the cubes on the box, so that both are equally easy to hit.
    public static class MoveArrows
    {
        public const int Count = 3;
        // In sizes of a cube.
        public const float TipLength = 4.5f;
        const float Clearance = 3f;
        const float Length = 0.14f;
        // Close by, a hand has to fit between them.
        const float ShortestLength = 0.15f;
        // Nearer to the zero point the arrow is only a line, and the trigger is for the object itself.
        public const float ShaftStart = 0.25f;

        public static Vector3 Direction(int axis) => axis == 0 ? Vector3.right : axis == 1 ? Vector3.up : Vector3.forward;

        public static float LengthAt(float distance, float viewScale) => Mathf.Max(Length * distance, ShortestLength * viewScale);

        // The middle of the tip.
        public static Vector3 Tip(Vector3 origin, int axis, float length, float size) =>
            origin + Direction(axis) * (length - size * TipLength * 0.5f);

        // Long enough to end beyond a cube that would be in the way of a tip. The cube is seen from the zero point.
        public static float Past(Vector3 cube, float length, float size)
        {
            for (int axis = 0; axis < Count; axis++)
            {
                float along = cube[axis];
                cube[axis] = 0f;
                float beside = cube.magnitude;
                cube[axis] = along;
                if (beside < size * Clearance && along > length - size * (TipLength + Clearance) && along < length + size * Clearance)
                    length = along + size * (TipLength + Clearance);
            }
            return length;
        }

        // How far the ray misses the thick part of an arrow. Aimed at the zero point it always does, even when
        // the arrow points almost straight at the eye.
        public static float MissShaft(Ray ray, Vector3 origin, int axis, float length, out float distance)
        {
            Vector3 direction = Direction(axis);
            distance = 0f;
            if (!HandlePull.TryAlongLine(origin, direction, ray, out float along) || along < length * ShaftStart)
                return float.MaxValue;
            Vector3 point = origin + direction * Mathf.Min(along, length);
            distance = Vector3.Dot(point - ray.origin, ray.direction);
            return distance > 0f ? Vector3.Distance(point, ray.GetPoint(distance)) : float.MaxValue;
        }

        // How far a hand is from the thick part.
        public static float FromShaft(Vector3 hand, Vector3 origin, int axis, float length)
        {
            Vector3 direction = Direction(axis);
            float along = Vector3.Dot(hand - origin, direction);
            return along < length * ShaftStart ? float.MaxValue : Vector3.Distance(hand, origin + direction * Mathf.Min(along, length));
        }
    }
}
