using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // Builds the whole body as one mesh. Every point knows the part it moves with, and the shader puts it there.
    // The trunk is modelled around the middle of the belt; an arm part starts at 0 and points along z.
    public static class BodyMesh
    {
        public const int PartCount = 8;

        const int TrunkSides = 24;
        const int LimbSides = 14;
        const int CapRings = 4;

        static readonly Color Shirt = new Color(0.2f, 0.36f, 0.5f);
        static readonly Color Cuff = new Color(0.13f, 0.24f, 0.35f);
        static readonly Color Trousers = new Color(0.2f, 0.21f, 0.25f);
        static readonly Color Belt = new Color(0.25f, 0.15f, 0.08f);
        static readonly Color Buckle = new Color(0.75f, 0.65f, 0.4f);
        static readonly Color Glove = new Color(0.12f, 0.12f, 0.14f);

        // Height above the belt, half width, half depth. A repeated height makes a hard edge or a change of colour.
        static readonly (float y, float x, float z, Color color)[] Trunk =
        {
            (-0.125f, 0.09f, 0.06f, Trousers),
            (-0.11f, 0.145f, 0.1f, Trousers),
            (-0.075f, 0.176f, 0.124f, Trousers),
            (-0.024f, 0.183f, 0.13f, Trousers),
            (-0.024f, 0.183f, 0.13f, Belt),
            (-0.022f, 0.19f, 0.137f, Belt),
            (0.022f, 0.189f, 0.136f, Belt),
            (0.024f, 0.182f, 0.129f, Belt),
            (0.024f, 0.182f, 0.129f, Shirt),
            (0.1f, 0.17f, 0.117f, Shirt),
            (0.19f, 0.168f, 0.112f, Shirt),
            (0.29f, 0.178f, 0.112f, Shirt),
            (0.37f, 0.188f, 0.106f, Shirt),
            (0.42f, 0.188f, 0.095f, Shirt),
            (0.455f, 0.172f, 0.082f, Shirt),
            (0.48f, 0.13f, 0.07f, Shirt),
            (0.494f, 0.076f, 0.06f, Shirt),
            (0.494f, 0.076f, 0.06f, Cuff),
            (0.506f, 0.062f, 0.05f, Cuff),
        };

        class Points
        {
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            // First part, second part, share of the second one.
            public readonly List<Vector3> Parts = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();
        }

        public static Mesh Create()
        {
            var points = new Points();
            AddTrunk(points);
            AddBuckle(points);
            AddArm(points, BodyPart.LeftUpperArm);
            AddArm(points, BodyPart.RightUpperArm);

            var mesh = new Mesh { name = "Player Body", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(points.Positions);
            mesh.SetNormals(points.Normals);
            mesh.SetColors(points.Colors);
            mesh.SetUVs(0, points.Parts);
            mesh.SetTriangles(points.Triangles, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        static void AddTrunk(Points points)
        {
            int first = points.Positions.Count;
            for (int ring = 0; ring < Trunk.Length; ring++)
            {
                var (y, x, z, color) = Trunk[ring];
                // The slope of the outline at this ring, from its neighbours of the same colour.
                int below = ring > 0 && Trunk[ring - 1].color == color ? ring - 1 : ring;
                int above = ring < Trunk.Length - 1 && Trunk[ring + 1].color == color ? ring + 1 : ring;
                float rise = Mathf.Max(0.0001f, Trunk[above].y - Trunk[below].y);
                float slope = -(Trunk[above].x - Trunk[below].x) / rise;
                float chest = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.26f, y));
                for (int side = 0; side <= TrunkSides; side++)
                {
                    float angle = side * 2f * Mathf.PI / TrunkSides;
                    Vector2 round = Rounded(angle);
                    points.Positions.Add(new Vector3(round.x * x, y, round.y * z));
                    points.Normals.Add(new Vector3(Mathf.Sin(angle) / x * z, slope * z / x, Mathf.Cos(angle)).normalized);
                    points.Colors.Add(color.linear);
                    points.Parts.Add(new Vector3((int)BodyPart.Pelvis, (int)BodyPart.Chest, chest));
                }
            }
            AddRings(points, first, Trunk.Length, TrunkSides);
            AddLid(points, Trunk[0].y, -1f, Trunk[0].x, Trunk[0].z, Trousers, 0f);
            AddLid(points, Trunk[Trunk.Length - 1].y, 1f, Trunk[Trunk.Length - 1].x, Trunk[Trunk.Length - 1].z, Cuff, 1f);
        }

        // A little squarer than an ellipse.
        static Vector2 Rounded(float angle)
        {
            float x = Mathf.Sin(angle);
            float z = Mathf.Cos(angle);
            return new Vector2(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.85f), Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 0.85f));
        }

        static void AddLid(Points points, float y, float up, float x, float z, Color color, float chest)
        {
            int middle = points.Positions.Count;
            for (int side = -1; side <= TrunkSides; side++)
            {
                Vector2 round = side < 0 ? Vector2.zero : Rounded(side * 2f * Mathf.PI / TrunkSides);
                points.Positions.Add(new Vector3(round.x * x, y, round.y * z));
                points.Normals.Add(new Vector3(0f, up, 0f));
                points.Colors.Add(color.linear);
                points.Parts.Add(new Vector3((int)BodyPart.Pelvis, (int)BodyPart.Chest, chest));
            }
            for (int side = 0; side < TrunkSides; side++)
            {
                points.Triangles.Add(middle);
                points.Triangles.Add(middle + (up > 0f ? side + 1 : side + 2));
                points.Triangles.Add(middle + (up > 0f ? side + 2 : side + 1));
            }
        }

        static void AddBuckle(Points points)
        {
            const float front = 0.143f;
            var half = new Vector2(0.026f, 0.02f);
            AddFace(points, new Vector3(0f, 0f, front), new Vector3(half.x, 0f, 0f), new Vector3(0f, half.y, 0f));
            AddFace(points, new Vector3(0f, half.y, front - 0.01f), new Vector3(half.x, 0f, 0f), new Vector3(0f, 0f, -0.01f));
            AddFace(points, new Vector3(0f, -half.y, front - 0.01f), new Vector3(half.x, 0f, 0f), new Vector3(0f, 0f, 0.01f));
            AddFace(points, new Vector3(half.x, 0f, front - 0.01f), new Vector3(0f, 0f, -0.01f), new Vector3(0f, half.y, 0f));
            AddFace(points, new Vector3(-half.x, 0f, front - 0.01f), new Vector3(0f, 0f, 0.01f), new Vector3(0f, half.y, 0f));
        }

        // Seen from the side that right x up points away from.
        static void AddFace(Points points, Vector3 middle, Vector3 right, Vector3 up)
        {
            int first = points.Positions.Count;
            Vector3 normal = Vector3.Cross(right, up).normalized;
            for (int i = 0; i < 4; i++)
            {
                points.Positions.Add(middle + right * (i % 2 * 2 - 1) + up * (i / 2 * 2 - 1));
                points.Normals.Add(normal);
                points.Colors.Add(Buckle.linear);
                points.Parts.Add(new Vector3((int)BodyPart.Pelvis, (int)BodyPart.Pelvis, 0f));
            }
            points.Triangles.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 });
        }

        // The parts of an arm overlap with round ends, so an elbow bends without a gap.
        static void AddArm(Points points, BodyPart upperArm)
        {
            int part = (int)upperArm;
            AddLimb(points, part, 0f, ArmPose.UpperArm, 0.06f, 0.044f, Shirt, Shirt);
            AddLimb(points, part + 1, 0f, ArmPose.Forearm - 0.045f, 0.044f, 0.034f, Shirt, Shirt);
            AddLimb(points, part + 1, ArmPose.Forearm - 0.045f, ArmPose.Forearm - 0.01f, 0.037f, 0.036f, Cuff, Cuff, 0.3f);
            AddLimb(points, part + 2, 0f, 0.07f, 0.027f, 0.032f, Glove, Glove);
        }

        // A tapered tube with a round cap at each end. Flat: how far the caps reach, as a share of the radius.
        static void AddLimb(Points points, int part, float from, float to, float startRadius, float endRadius, Color start, Color end, float flat = 1f)
        {
            int first = points.Positions.Count;
            int rings = 2 * (CapRings + 1);
            for (int ring = 0; ring < rings; ring++)
            {
                bool atEnd = ring > CapRings;
                float pitch = (atEnd ? ring - CapRings - 1 : ring - CapRings) * 0.5f * Mathf.PI / CapRings;
                float radius = atEnd ? endRadius : startRadius;
                float z = (atEnd ? to : from) + Mathf.Sin(pitch) * radius * flat;
                float around = Mathf.Cos(pitch) * radius;
                for (int side = 0; side <= LimbSides; side++)
                {
                    float angle = side * 2f * Mathf.PI / LimbSides;
                    var outwards = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                    points.Positions.Add(outwards * around + new Vector3(0f, 0f, z));
                    points.Normals.Add((outwards * Mathf.Cos(pitch) + new Vector3(0f, 0f, Mathf.Sin(pitch) / flat)).normalized);
                    points.Colors.Add((atEnd ? end : start).linear);
                    points.Parts.Add(new Vector3(part, part, 0f));
                }
            }
            AddRings(points, first, rings, LimbSides, true);
        }

        static void AddRings(Points points, int first, int rings, int sides, bool turned = false)
        {
            int stride = sides + 1;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = first + ring * stride + side;
                    int b = a + stride;
                    points.Triangles.Add(a);
                    points.Triangles.Add(turned ? b : a + 1);
                    points.Triangles.Add(turned ? a + 1 : b);
                    points.Triangles.Add(a + 1);
                    points.Triangles.Add(turned ? b : b + 1);
                    points.Triangles.Add(turned ? b + 1 : b);
                }
            }
        }
    }
}
