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

        // The middle of its front edge, on top.
        public Vector3 front;
        // The way across it, from the front to the back edge, in degrees.
        public float turn;
        public float width;
        public float depth;

        // From touching both front corners in any order, and the back edge anywhere.
        public static bool TryRead(Vector3 left, Vector3 right, Vector3 back, out RealTable table)
        {
            table = null;
            Vector3 middle = (left + right) * 0.5f;
            float width = RealEdge.Width(left, right);
            if (width < Narrowest || width > Widest || Mathf.Abs(left.y - right.y) > RealEdge.Slope || Mathf.Abs(back.y - middle.y) > RealEdge.Slope)
                return false;
            Quaternion across = RealEdge.Across(left, right);
            float depth = Vector3.Dot(back - middle, across * Vector3.forward);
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

        // Its front corners.
        internal RealEdge Edge
        {
            get
            {
                Vector3 half = Quaternion.Euler(0f, turn, 0f) * new Vector3(width * 0.5f, 0f, 0f);
                return new RealEdge(front - half, front + half);
            }
        }
    }
}
