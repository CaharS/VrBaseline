using UnityEngine;

namespace VrBaseline.Player
{
    // Two points of the player's real room that they find again with a controller. Touching both once more tells how
    // everything has moved.
    public readonly struct RealEdge
    {
        // How much higher one of them may be touched than the other.
        public const float Slope = 0.08f;
        // How much further apart they may be than before.
        const float SameWidth = 0.1f;

        readonly Vector3 _left;
        readonly Vector3 _right;
        // Walls look the same at every height.
        readonly bool _isUpright;

        public RealEdge(Vector3 left, Vector3 right, bool isUpright = false)
        {
            _left = left;
            _right = right;
            _isUpright = isUpright;
        }

        public Vector3 Middle => (_left + _right) * 0.5f;

        // In any order: the right one is where the player has their right. Fails when they belong to something else.
        public bool TryFind(Vector3 left, Vector3 right, Quaternion look, out Pose move)
        {
            move = Pose.identity;
            if (Vector3.Dot(look * Vector3.right, right - left) < 0f)
                (left, right) = (right, left);
            if (Mathf.Abs(Width(left, right) - Width(_left, _right)) > SameWidth || !_isUpright && Mathf.Abs(left.y - right.y) > Slope)
                return false;
            move.rotation = Across(left, right) * Quaternion.Inverse(Across(_left, _right));
            move.position = (left + right) * 0.5f - move.rotation * Middle;
            if (_isUpright)
                move.position.y = 0f;
            return true;
        }

        public static float Width(Vector3 left, Vector3 right) => new Vector2(right.x - left.x, right.z - left.z).magnitude;

        // Level, away from whoever has the one on their left and the other on their right.
        public static Quaternion Across(Vector3 left, Vector3 right)
        {
            Vector3 across = Vector3.Cross(right - left, Vector3.up);
            return across.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(across) : Quaternion.identity;
        }
    }
}
