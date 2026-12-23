using UnityEngine;

namespace VrBaseline.Authoring
{
    // Finds room for copies and new objects: things that overlap would be thrown apart as soon as the game
    // starts. When everything around is taken, the first choice is as good as any.
    public static class FreePlace
    {
        const float Gap = 0.05f;
        const float Shrink = 0.9f;
        const float LeastAhead = 1f;
        const float LeastRoom = 0.6f;
        // Ground further below the eyes than this is out of reach.
        const float DeepestGround = 3f;
        const float FloatBelow = 0.5f;
        // Things stand on what is this much wider: a crate on a table, but not a crate on a crate.
        const float LeastSupport = 1.2f;
        const int GroundLayers = 1;

        // Beside the original as the player sees it. The box is along the axes of the pose.
        public static Vector3 Beside(Pose pose, in Bounds box, Vector3 right)
        {
            Vector3 side = Straight(right);
            Vector3 away = Vector3.Cross(side, Vector3.up);
            Vector3 center = pose.position + pose.rotation * box.center;
            Vector3 first = Step(pose.rotation, box.size, side);
            Physics.SyncTransforms();
            for (int i = 0; i < 5; i++)
            {
                Vector3 offset = i == 0 ? first
                    : Step(pose.rotation, box.size, i == 1 ? -side : i == 2 ? -away : i == 3 ? away : Vector3.up);
                if (IsFree(center + offset, box, pose.rotation))
                    return offset;
            }
            return first;
        }

        // Where to put something new so that it stands in front of the player. Focus is what the player looks at
        // in the model; without it, as far ahead as the thing is large.
        public static Vector3 Ahead(Transform eye, Vector3? focus, in Bounds box, Quaternion rotation, float step)
        {
            Vector3 look = eye.forward;
            look.y = 0f;
            look = look.sqrMagnitude > 1e-4f ? look.normalized : Vector3.forward;
            Vector3 middle = focus ?? eye.position + look * Mathf.Max(LeastAhead, Width(rotation, box.size, look) * 0.5f + LeastRoom);
            Vector3 right = Vector3.Cross(Vector3.up, look);
            Physics.SyncTransforms();
            Vector3 best = default;
            for (int i = 0; i < 7; i++)
            {
                Vector3 direction = i == 0 ? Vector3.zero : i % 3 == 0 ? look : i % 3 == 1 ? right : -right;
                Vector3 place = Stand(eye.position.y, middle + direction * (Width(rotation, box.size, direction) + Gap) * ((i + 2) / 3),
                    focus.HasValue, box, rotation, step, out bool steady);
                if (i == 0)
                    best = place;
                if (steady && IsFree(place + rotation * box.center, box, rotation))
                    return place;
            }
            return best;
        }

        // The position that puts the box on the ground around there, or in the air when there is none near.
        static Vector3 Stand(float eyeHeight, Vector3 middle, bool anyGround, in Bounds box, Quaternion rotation, float step, out bool steady)
        {
            float half = Width(rotation, box.size, Vector3.up) * 0.5f;
            bool found = Physics.Raycast(new Vector3(middle.x, eyeHeight, middle.z), Vector3.down, out RaycastHit hit,
                anyGround ? Mathf.Infinity : DeepestGround, GroundLayers, QueryTriggerInteraction.Ignore);
            Vector3 support = found ? hit.collider.bounds.size : Vector3.positiveInfinity;
            steady = support.x >= Width(rotation, box.size, Vector3.right) * LeastSupport
                     && support.z >= Width(rotation, box.size, Vector3.forward) * LeastSupport;
            middle.y = found ? hit.point.y + half : eyeHeight - FloatBelow;
            Vector3 place = middle - rotation * box.center;
            if (step <= 0f)
                return place;
            return new Vector3(Mathf.Round(place.x / step) * step, place.y, Mathf.Round(place.z / step) * step);
        }

        static bool IsFree(Vector3 center, in Bounds box, Quaternion rotation) =>
            !Physics.CheckBox(center, box.extents * Shrink, rotation, ~0, QueryTriggerInteraction.Ignore);

        static Vector3 Step(Quaternion rotation, Vector3 size, Vector3 direction) =>
            direction * (Mathf.Ceil((Width(rotation, size, direction) + Gap) * 20f) / 20f);

        static float Width(Quaternion rotation, Vector3 size, Vector3 direction)
        {
            Vector3 along = Quaternion.Inverse(rotation) * direction;
            return Mathf.Abs(along.x) * size.x + Mathf.Abs(along.y) * size.y + Mathf.Abs(along.z) * size.z;
        }

        static Vector3 Straight(Vector3 right) => Mathf.Abs(right.x) >= Mathf.Abs(right.z)
            ? new Vector3(Mathf.Sign(right.x), 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(right.z));
    }
}
