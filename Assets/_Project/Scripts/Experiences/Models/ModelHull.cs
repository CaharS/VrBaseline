using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Experiences.Models
{
    // The few points that stick out furthest. Making a hull of all points of a large model takes half a minute, and
    // physics would only keep about as many of them.
    static class ModelHull
    {
        const int Directions = 200;
        const float Thinnest = 0.002f;

        // Null for something flat, which has no hull. Safe on any thread.
        public static Vector3[] Find(Vector3[] points, Vector3 size)
        {
            var chosen = new List<Vector3>();
            if (points.Length <= Directions)
            {
                chosen.AddRange(points);
            }
            else
            {
                var known = new HashSet<int>();
                Vector3 scale = new Vector3(1f / Mathf.Max(size.x, 1e-6f), 1f / Mathf.Max(size.y, 1e-6f), 1f / Mathf.Max(size.z, 1e-6f));
                for (int d = 0; d < Directions; d++)
                {
                    int furthest = Furthest(points, Vector3.Scale(Direction(d), scale));
                    if (known.Add(furthest))
                        chosen.Add(points[furthest]);
                }
            }
            return IsFlat(chosen, Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * Thinnest) ? null : chosen.ToArray();
        }

        // Evenly over a ball, apart from the first ones, which find the corners of boxes.
        static Vector3 Direction(int index)
        {
            if (index < 8)
                return new Vector3((index & 1) == 0 ? 1f : -1f, (index & 2) == 0 ? 1f : -1f, (index & 4) == 0 ? 1f : -1f);
            float height = 1f - 2f * (index + 0.5f) / Directions;
            float angle = index * 2.3999632f;
            float radius = Mathf.Sqrt(1f - height * height);
            return new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
        }

        static int Furthest(Vector3[] points, Vector3 direction)
        {
            float most = float.MinValue;
            int furthest = 0;
            for (int i = 0; i < points.Length; i++)
            {
                float far = points[i].x * direction.x + points[i].y * direction.y + points[i].z * direction.z;
                if (far <= most)
                    continue;
                most = far;
                furthest = i;
            }
            return furthest;
        }

        static bool IsFlat(List<Vector3> points, float thickness)
        {
            Vector3 start = points[0];
            Vector3 along = Vector3.zero;
            foreach (Vector3 point in points)
            {
                if ((point - start).sqrMagnitude > along.sqrMagnitude)
                    along = point - start;
            }
            along = along.normalized;
            Vector3 normal = Vector3.zero;
            foreach (Vector3 point in points)
            {
                Vector3 across = Vector3.Cross(along, point - start);
                if (across.sqrMagnitude > normal.sqrMagnitude)
                    normal = across;
            }
            normal = normal.magnitude > thickness ? normal.normalized : Vector3.zero;
            foreach (Vector3 point in points)
            {
                if (Mathf.Abs(Vector3.Dot(point - start, normal)) > thickness)
                    return false;
            }
            return true;
        }
    }
}
