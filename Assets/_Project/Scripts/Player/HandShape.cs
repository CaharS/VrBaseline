using UnityEngine;

namespace VrBaseline.Player
{
    // A hand without fingers: an egg with a thumb and a wrist, seen from the controller's pointing pose. The egg lies where the
    // controller is, so that the controller's buttons can sit on its surface close to where they really are.
    internal static class HandShape
    {
        public static readonly Color Color = new Color(0.25f, 0.265f, 0.31f);

        const int EggRings = 16;
        const int EggSides = 24;
        const int TubeSides = 12;
        const int CapRings = 3;
        const int Steps = 3;

        static readonly Vector3 Middle = new Vector3(0f, -0.029f, -0.08f);
        // Half of its width, height and length. The back end lies lower, towards the wrist.
        static readonly Vector3 HalfSize = new Vector3(0.034f, 0.024f, 0.065f);
        static readonly Quaternion Tilt = Quaternion.Euler(-20f, 0f, 0f);

        // Of the left hand, beside the stick: place and thickness.
        static readonly Vector4[] Thumb =
        {
            new Vector4(-0.02f, -0.023f, -0.098f, 0.0165f),
            new Vector4(-0.033f, -0.011f, -0.079f, 0.015f),
            new Vector4(-0.036f, -0.0015f, -0.061f, 0.0132f),
            new Vector4(-0.0325f, 0.0035f, -0.046f, 0.0115f),
        };

        // Ends in the sleeve.
        static readonly Vector4[] Wrist =
        {
            new Vector4(0f, -0.046f, -0.148f, 0.0245f),
            new Vector4(0f, -0.042f, -0.127f, 0.0255f),
            new Vector4(0f, -0.036f, -0.105f, 0.0235f),
        };

        // The left hand; the right one is the same in a mirror.
        public static Mesh Create()
        {
            var points = new BodyPoints();
            Add(points, 0, -1f);
            var mesh = new Mesh { name = "Hand", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points.Positions);
            mesh.SetNormals(points.Normals);
            mesh.SetTriangles(points.Triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Side: -1 left, 1 right.
        public static void Add(BodyPoints points, int part, float side)
        {
            AddEgg(points, part, side);
            AddTube(points, part, side, Thumb);
            AddTube(points, part, side, Wrist);
        }

        // How far a point is from the middle of the egg: 1 on its surface.
        public static float Reach(Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(Tilt) * (point - Middle);
            return new Vector3(local.x / HalfSize.x, local.y / HalfSize.y, local.z / HalfSize.z).magnitude;
        }

        static void AddEgg(BodyPoints points, int part, float side)
        {
            int first = points.Count;
            for (int ring = 0; ring <= EggRings; ring++)
            {
                float pitch = ((float)ring / EggRings - 0.5f) * Mathf.PI;
                for (int s = 0; s <= EggSides; s++)
                {
                    float angle = s * 2f * Mathf.PI / EggSides;
                    var ball = new Vector3(Mathf.Sin(angle) * Mathf.Cos(pitch), Mathf.Cos(angle) * Mathf.Cos(pitch), Mathf.Sin(pitch));
                    var normal = new Vector3(ball.x / HalfSize.x, ball.y / HalfSize.y, ball.z / HalfSize.z).normalized;
                    Add(points, part, side, Middle + Tilt * Vector3.Scale(ball, HalfSize), Tilt * normal);
                }
            }
            points.AddRings(first, EggRings + 1, EggSides);
        }

        // A smooth tube with round ends.
        static void AddTube(BodyPoints points, int part, float side, Vector4[] path)
        {
            int first = points.Count;
            int last = (path.Length - 1) * Steps;
            for (int i = -CapRings; i <= last + CapRings; i++)
            {
                float at = Mathf.Clamp(i, 0, last) / (float)Steps;
                Vector4 here = Between(path, at);
                Vector3 way = ((Vector3)(Between(path, at + 0.05f) - Between(path, at - 0.05f))).normalized;
                Vector3 x = Vector3.ProjectOnPlane(Vector3.right, way).normalized;
                Vector3 y = Vector3.Cross(way, x);
                // 0 along the tube, up to a quarter turn at the tip of a cap.
                float pitch = (i < 0 ? i : Mathf.Max(0, i - last)) * 0.5f * Mathf.PI / CapRings;
                for (int s = 0; s <= TubeSides; s++)
                {
                    float angle = s * 2f * Mathf.PI / TubeSides;
                    Vector3 normal = (x * Mathf.Cos(angle) + y * Mathf.Sin(angle)) * Mathf.Cos(pitch) + way * Mathf.Sin(pitch);
                    Add(points, part, side, (Vector3)here + normal * here.w, normal);
                }
            }
            points.AddRings(first, last + 2 * CapRings + 1, TubeSides);
        }

        // A Catmull-Rom curve; it goes straight on beyond its ends.
        static Vector4 Between(Vector4[] path, float at)
        {
            int from = Mathf.Clamp((int)at, 0, path.Length - 2);
            float t = at - from;
            Vector4 b = path[from];
            Vector4 c = path[from + 1];
            Vector4 a = from > 0 ? path[from - 1] : 2f * b - c;
            Vector4 d = from < path.Length - 2 ? path[from + 2] : 2f * c - b;
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * (t * t) + (3f * b - a - 3f * c + d) * (t * t * t));
        }

        static void Add(BodyPoints points, int part, float side, Vector3 position, Vector3 normal)
        {
            position.x *= -side;
            normal.x *= -side;
            points.Add(position, normal, Color, part);
        }
    }
}
