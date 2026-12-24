using System;
using UnityEngine;

namespace VrBaseline.Player
{
    // What stands in the player's own room. Theirs and not the experience's, so it is kept in their profile.
    [Serializable]
    public class RealRoom
    {
        // A seat turned less than this away from the table faces it: nobody looks ahead that exactly.
        const float FacesTable = 15f;

        // Null when not measured.
        public RealSeat seat;
        public RealTable table;

        public void SetSeat(RealSeat measured)
        {
            seat = measured;
            FaceTable();
        }

        public void SetTable(RealTable measured)
        {
            table = measured;
            FaceTable();
        }

        // Everything together: the headset has another idea of where the room is.
        public void Move(Pose move)
        {
            float turned = move.rotation.eulerAngles.y;
            if (seat != null)
            {
                seat.eyes = move.position + move.rotation * seat.eyes;
                seat.turn = Mathf.Repeat(seat.turn + turned, 360f);
            }
            if (table != null)
            {
                table.front = move.position + move.rotation * table.front;
                table.turn = Mathf.Repeat(table.turn + turned, 360f);
            }
        }

        void FaceTable()
        {
            if (seat != null && table != null && Mathf.Abs(Mathf.DeltaAngle(seat.turn, table.turn)) < FacesTable)
                seat.turn = table.turn;
        }
    }
}
