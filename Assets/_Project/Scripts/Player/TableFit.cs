using UnityEngine;

namespace VrBaseline.Player
{
    // Moves a seat like the one of a car, until the table in front of it is where the player's real one is. Tables stay
    // where they are, with everything on them. Works in the space of the seat: on the floor below it, forward is ahead.
    public static class TableFit
    {
        // Whoever sits at a table has its edge that close to their eyes, more or less in front of them.
        const float Reach = 0.9f;
        const float Behind = 0.2f;
        const float Highest = 0.1f;
        const float Lowest = 1f;
        const float MostTurned = 45f;
        // What a hand does not notice.
        const float Unnoticed = 0.03f;

        // How far the edge is from somebody in the seat, or infinity when they do not sit at that table.
        public static float Distance(Pose edge, float eyeHeight)
        {
            Vector3 away = edge.position - new Vector3(0f, eyeHeight, 0f);
            bool sitsAtIt = away.y < -Highest && away.y > -Lowest && away.z > -Behind && IsAhead(Turn(edge.rotation));
            away.y = 0f;
            return sitsAtIt && away.magnitude < Reach ? away.magnitude : Mathf.Infinity;
        }

        // Where the seat goes. False when the player's real table is not in front of their real seat. It does not fit
        // when the limits end the way there too early.
        public static bool TryFind(Pose edge, float eyeHeight, ITable limits, RealRoom room, out Pose seat, out bool fits)
        {
            seat = Pose.identity;
            fits = true;
            if (room.seat == null || room.table == null)
                return false;
            float realTurn = Mathf.DeltaAngle(room.seat.turn, room.table.turn);
            // Across the table: to its middle, and to its front edge.
            Vector3 real = Quaternion.Euler(0f, -room.table.turn, 0f) * (room.table.front - room.seat.eyes);
            if (!IsAhead(realTurn) || Mathf.Abs(real.x) > room.table.width * 0.5f || real.z < -Behind || real.z > Reach)
                return false;

            Quaternion across = Quaternion.Euler(0f, Turn(edge.rotation), 0f);
            var eyes = new Vector3(0f, eyeHeight, 0f);
            Vector3 wanted = Quaternion.Inverse(across) * (edge.position - eyes) - real;
            var moved = new Vector3(0f, Mathf.Clamp(wanted.y, -limits.UpLimit, limits.UpLimit), Mathf.Clamp(wanted.z, -limits.AheadLimit, limits.AheadLimit));
            seat = new Pose(across * moved, across * Quaternion.Euler(0f, -realTurn, 0f));
            fits = Mathf.Abs(wanted.y - moved.y) < Unnoticed && Mathf.Abs(wanted.z - moved.z) < Unnoticed;
            return true;
        }

        static float Turn(Quaternion rotation) => Mathf.DeltaAngle(0f, PlayerSeating.Ahead(rotation).eulerAngles.y);

        static bool IsAhead(float turn) => Mathf.Abs(turn) < MostTurned;
    }
}
