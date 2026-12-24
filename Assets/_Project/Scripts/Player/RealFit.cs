using UnityEngine;

namespace VrBaseline.Player
{
    static class RealFit
    {
        // Feet, hands and whatever is put down notice more than this.
        const float SameHeight = 0.12f;
        const float Upright = 0.7f;

        // Where the real room has to be for a thing in it to be where the experience has the same. Its floor stays as high
        // as it is. What the two leave open, such as the way around a pole or along a wall, keeps the player as near as
        // possible to where they are. Turns: also turns the room for that.
        public static bool TryFind(RealThing thing, Pose place, Vector3 size, Pose room, Vector3 eyes, bool turns, out Pose fitted, out float moved)
        {
            fitted = room;
            moved = 0f;
            bool isPole = thing.kind == RealThingKind.Pole;
            bool stands = isPole && IsUpright(thing.Rotation);
            if (isPole && stands != IsUpright(place.rotation))
                return false;

            Vector3 eyesInRoom = Quaternion.Inverse(room.rotation) * (eyes - room.position);
            Vector3 real = thing.position;
            Vector3 there = place.position;
            float turn = 0f;
            float length = 0f;
            if (stands)
            {
                if (turns)
                    turn = Turn(room.rotation * (eyesInRoom - real), eyes - there);
            }
            else if (isPole)
            {
                turn = Turn(room.rotation * thing.Rotation * Vector3.up, place.rotation * Vector3.up);
                // It has no beginning and no end.
                if (Mathf.Abs(turn) > 90f)
                    turn -= 180f * Mathf.Sign(turn);
                if (Mathf.Abs(room.position.y + real.y - there.y) > SameHeight)
                    return false;
                length = size.y;
            }
            else
            {
                turn = Turn(room.rotation * thing.Rotation * Vector3.forward, place.rotation * Vector3.forward);
                if (thing.HasTop && Mathf.Abs(room.position.y + thing.Top - there.y - size.y * 0.5f) > SameHeight)
                    return false;
                // The side that the player gets to.
                real += thing.Rotation * new Vector3(0f, 0f, -thing.size.z * 0.5f);
                there += place.rotation * new Vector3(0f, 0f, -size.z * 0.5f);
                if (thing.kind == RealThingKind.Wall)
                    length = size.x;
            }

            Quaternion turned = Quaternion.AngleAxis(turn, Vector3.up) * room.rotation;
            Vector3 position = there - turned * real;
            Vector3 aside = eyes - (position + turned * eyesInRoom);
            if (length > 0f)
            {
                Vector3 along = Vector3.ProjectOnPlane(place.rotation * (isPole ? Vector3.up : Vector3.right), Vector3.up).normalized;
                position += along * Mathf.Clamp(Vector3.Dot(aside, along), -length * 0.5f, length * 0.5f);
            }
            position.y = room.position.y;
            fitted = new Pose(position, turned);
            moved = Vector3.ProjectOnPlane(position + turned * eyesInRoom - eyes, Vector3.up).magnitude;
            return true;
        }

        static bool IsUpright(Quaternion rotation) => Mathf.Abs((rotation * Vector3.up).y) > Upright;

        static float Turn(Vector3 from, Vector3 to) =>
            Vector3.SignedAngle(Vector3.ProjectOnPlane(from, Vector3.up), Vector3.ProjectOnPlane(to, Vector3.up), Vector3.up);
    }
}
