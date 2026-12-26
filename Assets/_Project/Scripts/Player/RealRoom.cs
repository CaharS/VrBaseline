using System;
using System.Collections.Generic;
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
        // As many as the player likes. They come along wherever the player goes.
        public List<RealThing> things = new List<RealThing>();
        // Otherwise they can always be seen.
        public bool showsThingsOnlyNear;
        // How much is seen of them; at 0 nothing at all.
        public float opacity = 1f;
        public RealThingsContact contact;

        internal bool IsEmpty => seat == null && table == null && things.Count == 0;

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
            for (int i = 0; i < things.Count; i++)
                things[i].Move(move);
        }

        // Two points that put everything right when touched again, and what they belong to: null is the table in front of
        // the seat.
        public bool TryGetEdge(out RealEdge edge, out RealThing of)
        {
            of = null;
            edge = default;
            if (table != null)
            {
                edge = table.Edge;
                return true;
            }
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i].TryGetEdge(out RealEdge found) && (of == null || Doubt(things[i].kind) < Doubt(of.kind)))
                {
                    of = things[i];
                    edge = found;
                }
            }
            return of != null;
        }

        // A wall ends where the player said so, and a chair is easily pushed aside.
        static int Doubt(RealThingKind kind) => kind == RealThingKind.Chair ? 2 : kind == RealThingKind.Wall ? 1 : 0;

        void FaceTable()
        {
            if (seat != null && table != null && Mathf.Abs(Mathf.DeltaAngle(seat.turn, table.turn)) < FacesTable)
                seat.turn = table.turn;
        }
    }
}
