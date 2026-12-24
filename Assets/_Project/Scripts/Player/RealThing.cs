using System;
using UnityEngine;

namespace VrBaseline.Player
{
    // Something that stands or hangs in the player's own room and never moves there: a pole, a wall, a step.
    [Serializable]
    public class RealThing
    {
        const float ShortestPole = 0.2f;
        const float ThinnestPole = 0.02f;
        const float ThickestPole = 0.5f;
        const float NarrowestWall = 0.3f;
        const float LowestWall = 0.3f;
        const float LowestTop = 0.04f;
        const float Longest = 12f;
        const float WallThickness = 0.1f;
        // How far in front of a wall or behind it one of its touches may be.
        const float Uneven = 0.12f;
        // Nobody touches that exactly, and nearly everything in a room is straight.
        const float Straight = 4f;
        const float AtFloor = 0.3f;
        const float TopThickness = 0.05f;
        // Nobody steps higher than this without holding on to something.
        const float HighestStep = 0.45f;

        public RealThingKind kind;
        // The middle of all of it, in the real room.
        public Vector3 position;
        // In degrees. A pole runs along its own up, everything else has its back in its own ahead.
        public Vector3 rotation;
        public Vector3 size = Vector3.one;

        internal Quaternion Rotation => Quaternion.Euler(rotation);
        // Something can lie on it, this high above the floor.
        internal bool HasTop => kind is RealThingKind.Box or RealThingKind.Table or RealThingKind.Chair;
        internal float Top => position.y + size.y * 0.5f;
        internal bool IsStep => kind == RealThingKind.Box && Top <= HighestStep;

        // A pole: two touches along it and one on the opposite side. A wall: both ends and how high it is. Everything
        // else has a top: both front corners and the back edge.
        public static bool TryRead(RealThingKind kind, Vector3 first, Vector3 second, Vector3 third, Vector3 head, out RealThing thing)
        {
            thing = new RealThing { kind = kind };
            bool fits = kind switch
            {
                RealThingKind.Pole => thing.ReadPole(first, second, third),
                RealThingKind.Wall => thing.ReadWall(first, second, third, head),
                _ => thing.ReadTop(first, second, third),
            };
            if (!fits)
                thing = null;
            return fits;
        }

        // Where it can be found again with two touches. Poles have no such points.
        public bool TryGetEdge(out RealEdge edge)
        {
            Vector3 half = size * 0.5f;
            edge = new RealEdge(ToRoom(new Vector3(-half.x, half.y, -half.z)), ToRoom(new Vector3(half.x, half.y, -half.z)), kind == RealThingKind.Wall);
            return kind != RealThingKind.Pole;
        }

        public void Move(Pose move)
        {
            position = move.position + move.rotation * position;
            rotation = (move.rotation * Rotation).eulerAngles;
        }

        // From a point in the room to the box around it.
        public float Distance(Vector3 point) => Distance(point, position, size);

        // From a point to what can be touched of it: there is only air under a table.
        public float DistanceToTouch(Vector3 point)
        {
            if (kind is not (RealThingKind.Table or RealThingKind.Chair))
                return Distance(point);
            float thickness = Mathf.Min(TopThickness, size.y);
            return Distance(point, new Vector3(position.x, Top - thickness * 0.5f, position.z), new Vector3(size.x, thickness, size.z));
        }

        float Distance(Vector3 point, Vector3 middle, Vector3 whole)
        {
            Vector3 local = Quaternion.Inverse(Rotation) * (point - middle);
            var outside = new Vector3(Mathf.Abs(local.x) - whole.x * 0.5f, Mathf.Abs(local.y) - whole.y * 0.5f, Mathf.Abs(local.z) - whole.z * 0.5f);
            return Vector3.Max(outside, Vector3.zero).magnitude;
        }

        // Whether a point is above or below its top, or no further than this beside it.
        public bool IsOver(Vector3 point, float margin)
        {
            Vector3 local = Quaternion.Inverse(Rotation) * (point - position);
            return Mathf.Abs(local.x) <= size.x * 0.5f + margin && Mathf.Abs(local.z) <= size.z * 0.5f + margin;
        }

        Vector3 ToRoom(Vector3 local) => position + Rotation * local;

        bool ReadPole(Vector3 first, Vector3 second, Vector3 opposite)
        {
            Vector3 along = second - first;
            float length = along.magnitude;
            if (length < ShortestPole || length > Longest)
                return false;
            Vector3 across = Vector3.ProjectOnPlane(opposite - first, along);
            if (across.magnitude > ThickestPole)
                return false;

            Vector3 middle = (first + second + across) * 0.5f;
            float lean = Vector3.Angle(along, Vector3.up);
            if (lean < Straight || lean > 180f - Straight)
            {
                float top = Mathf.Max(first.y, second.y);
                float bottom = Mathf.Min(first.y, second.y);
                if (bottom < AtFloor)
                    bottom = 0f;
                length = top - bottom;
                middle.y = (top + bottom) * 0.5f;
                along = Vector3.up;
            }
            else if (Mathf.Abs(lean - 90f) < Straight)
            {
                along.y = 0f;
            }
            float thickness = Mathf.Max(across.magnitude, ThinnestPole);
            position = middle;
            rotation = Quaternion.FromToRotation(Vector3.up, along).eulerAngles;
            size = new Vector3(thickness, length, thickness);
            return true;
        }

        bool ReadWall(Vector3 first, Vector3 second, Vector3 high, Vector3 head)
        {
            float width = RealEdge.Width(first, second);
            if (width < NarrowestWall || width > Longest || high.y < LowestWall)
                return false;
            Quaternion away = RealEdge.Across(first, second);
            Vector3 middle = (first + second) * 0.5f;
            if (Mathf.Abs(Vector3.Dot(high - middle, away * Vector3.forward)) > Uneven)
                return false;
            // The player is on this side of it.
            if (Vector3.Dot(head - middle, away * Vector3.forward) > 0f)
                away *= Quaternion.Euler(0f, 180f, 0f);
            middle.y = high.y * 0.5f;
            position = middle + away * Vector3.forward * (WallThickness * 0.5f);
            rotation = away.eulerAngles;
            size = new Vector3(width, high.y, WallThickness);
            return true;
        }

        bool ReadTop(Vector3 first, Vector3 second, Vector3 back)
        {
            if (!RealTable.TryRead(first, second, back, out RealTable top) || top.front.y < LowestTop)
                return false;
            var turned = Quaternion.Euler(0f, top.turn, 0f);
            position = top.front + turned * new Vector3(0f, 0f, top.depth * 0.5f);
            position.y = top.front.y * 0.5f;
            rotation = turned.eulerAngles;
            size = new Vector3(top.width, top.front.y, top.depth);
            return true;
        }
    }
}
