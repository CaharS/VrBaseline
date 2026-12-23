using UnityEngine;

namespace VrBaseline.Player
{
    // Recognises a player who stands with both arms held out to the sides, like a T.
    public static class ArmsOut
    {
        const float ShouldersBelowNeck = 0.1f;
        const float MostAboveOrBelow = 0.22f;
        const float ShortestReach = 0.35f;
        const float MostUneven = 0.2f;
        const float MostBent = 30f;
        const float LevelLook = 0.5f;

        // Neck and wrists with the floor at 0. Span: from wrist to wrist.
        public static bool TryRead(Vector3 neck, Vector3 look, Vector3 leftWrist, Vector3 rightWrist, out float span)
        {
            span = Vector3.Distance(leftWrist, rightWrist);
            float shoulders = neck.y - ShouldersBelowNeck;
            if (Mathf.Abs(leftWrist.y - shoulders) > MostAboveOrBelow || Mathf.Abs(rightWrist.y - shoulders) > MostAboveOrBelow
                || Mathf.Abs(look.y) > LevelLook)
                return false;
            var left = new Vector2(leftWrist.x - neck.x, leftWrist.z - neck.z);
            var right = new Vector2(rightWrist.x - neck.x, rightWrist.z - neck.z);
            return left.magnitude > ShortestReach && right.magnitude > ShortestReach
                   && Mathf.Abs(left.magnitude - right.magnitude) < MostUneven
                   && Vector2.Angle(left, -right) < MostBent
                   && Vector2.Dot(right, new Vector2(look.z, -look.x)) > 0f;
        }
    }
}
