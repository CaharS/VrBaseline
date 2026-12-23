using UnityEngine;

namespace VrBaseline.Authoring
{
    // Something on the selection that is pulled along a line, while everything else about it stays the same.
    public abstract class HandlePull
    {
        // What the selection looks like now.
        public Pose Pose { get; protected set; }
        public float Factor { get; protected set; } = 1f;

        // Where the handle was at first and which way it is pulled.
        public abstract Vector3 Origin { get; }
        public abstract Vector3 Direction { get; }

        // How far it was pulled in that direction, in metres. Step 0 is free.
        public abstract void Pull(float distance, float step);

        // Where on a line the ray passes closest; false when they run side by side.
        public static bool TryAlongLine(Vector3 origin, Vector3 direction, Ray ray, out float distance)
        {
            distance = 0f;
            float along = Vector3.Dot(direction, ray.direction);
            float spread = 1f - along * along;
            if (spread < 0.02f)
                return false;
            Vector3 offset = ray.origin - origin;
            distance = (Vector3.Dot(offset, direction) - Vector3.Dot(offset, ray.direction) * along) / spread;
            return true;
        }
    }
}
