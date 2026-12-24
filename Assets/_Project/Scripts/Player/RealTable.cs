using System;
using UnityEngine;

namespace VrBaseline.Player
{
    // The table the player really has in front of them, in the room they really are in.
    [Serializable]
    public class RealTable
    {
        const float Narrowest = 0.3f;
        const float Widest = 4f;
        const float Shallowest = 0.15f;
        const float Deepest = 2.5f;
        // How much higher one touched point may be than another.
        const float Slope = 0.08f;
        // How much the width may differ when the same corners are touched again.
        const float SameWidth = 0.1f;

        // The middle of its front edge, on top.
        public Vector3 front;
        // The way across it, from the front to the back edge, in degrees.
        public float turn;
        public float width;
        public float depth;

        // From touching both front corners and the back edge anywhere.
        public static bool TryRead(Vector3 left, Vector3 right, Vector3 back, out RealTable table)
        {
            table = null;
            Vector3 middle = (left + right) * 0.5f;
            float width = Width(left, right);
            if (width < Narrowest || width > Widest || Mathf.Abs(left.y - right.y) > Slope || Mathf.Abs(back.y - middle.y) > Slope)
                return false;
            Quaternion across = Across(left, right);
            float depth = Vector3.Dot(back - middle, across * Vector3.forward);
            // The corners were touched the other way round.
            if (depth < 0f)
            {
                across *= Quaternion.Euler(0f, 180f, 0f);
                depth = -depth;
            }
            if (depth < Shallowest || depth > Deepest)
                return false;
            table = new RealTable { front = middle, turn = across.eulerAngles.y, width = width, depth = depth };
            return true;
        }

        // How the table has moved, from touching the same front corners again. Fails when they belong to another one.
        public bool TryFind(Vector3 left, Vector3 right, out Pose move)
        {
            move = Pose.identity;
            if (Mathf.Abs(Width(left, right) - width) > SameWidth || Mathf.Abs(left.y - right.y) > Slope)
                return false;
            move.rotation = Across(left, right) * Quaternion.Euler(0f, -turn, 0f);
            move.position = (left + right) * 0.5f - move.rotation * front;
            return true;
        }

        static float Width(Vector3 left, Vector3 right) => new Vector2(right.x - left.x, right.z - left.z).magnitude;

        static Quaternion Across(Vector3 left, Vector3 right)
        {
            Vector3 across = Vector3.Cross(right - left, Vector3.up);
            return across.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(across) : Quaternion.identity;
        }
    }
}
