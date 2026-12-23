using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // Builds the whole body as one mesh. Every point knows the part it moves with, and the shader puts it there.
    // The trunk is modelled around the middle of the belt; an arm part starts at 0 and points along z. The hands are
    // open rings with the controller in the middle, and the head, for mirrors only, starts at the eyes.
    public static class BodyMesh
    {
        public const int PartCount = 9;

        const int TrunkSides = 24;
        const int LimbSides = 14;
        const int CapRings = 4;
        const int RingSteps = 18;
        const int FaceSteps = 10;

        // The ring, seen from the controller's pointing pose and around the thick end of the controller.
        static readonly Vector3 RingMiddle = new Vector3(0f, -0.028f, -0.068f);
        const float RingInside = 0.031f;
        const float RingOutside = 0.047f;
        const float RingHalfHeight = 0.023f;
        const float RingBevel = 0.006f;
        // Half of the opening, in degrees.
        const float RingOpening = 42f;

        const float HeadRadius = 0.088f;
        const float HeadBehindEyes = 0.085f;

        static readonly Color Shirt = new Color(0.2f, 0.36f, 0.5f);
        static readonly Color Cuff = new Color(0.13f, 0.24f, 0.35f);
        static readonly Color Trousers = new Color(0.2f, 0.21f, 0.25f);
        static readonly Color Belt = new Color(0.25f, 0.15f, 0.08f);
        static readonly Color Buckle = new Color(0.75f, 0.65f, 0.4f);
        static readonly Color Skin = new Color(0.93f, 0.72f, 0.16f);
        static readonly Color Ink = new Color(0.08f, 0.07f, 0.07f);

        // From the controller to the hand part: from the wrist to the middle of the ring.
        public static readonly Quaternion HandTurn = Quaternion.LookRotation(RingMiddle - ArmPose.HandToWrist);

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

        // Height above the eyes, radius. A new group starts at a hard edge.
        static readonly (float y, float radius, int group)[] Head =
        {
            (-0.22f, 0.048f, 0),
            (-0.125f, 0.048f, 0),
            (-0.125f, 0.05f, 1),
            (-0.125f, 0.06f, 1),
            (-0.117f, 0.078f, 1),
            (-0.1f, HeadRadius, 1),
            (0.05f, HeadRadius, 1),
            (0.067f, 0.078f, 1),
            (0.075f, 0.06f, 1),
            (0.075f, 0.042f, 1),
            (0.075f, 0.042f, 2),
            (0.1f, 0.042f, 2),
            (0.1f, 0.042f, 3),
            (0.1f, 0f, 3),
        };

        class Points
        {
            public readonly List<Vector3> Positions = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Color> Colors = new List<Color>();
            // First part, second part, share of the second one.
            public readonly List<Vector3> Parts = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();

            public int Count => Positions.Count;

            public void Add(Vector3 position, Vector3 normal, Color color, int part) => Add(position, normal, color, new Vector3(part, part, 0f));

            public void Add(Vector3 position, Vector3 normal, Color color, Vector3 parts)
            {
                Positions.Add(position);
                Normals.Add(normal);
                Colors.Add(color.linear);
                Parts.Add(parts);
            }

            // Seen from the side its normals point to.
            public void AddTriangle(int a, int b, int c)
            {
                Vector3 front = Vector3.Cross(Positions[b] - Positions[a], Positions[c] - Positions[a]);
                bool turned = Vector3.Dot(front, Normals[a] + Normals[b] + Normals[c]) < 0f;
                Triangles.Add(a);
                Triangles.Add(turned ? c : b);
                Triangles.Add(turned ? b : c);
            }
        }

        public static Mesh Create()
        {
            var points = new Points();
            AddTrunk(points);
            AddBuckle(points);
            AddArm(points, BodyPart.LeftUpperArm);
            AddArm(points, BodyPart.RightUpperArm);
            AddHead(points);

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
            int first = points.Count;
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
                    points.Add(new Vector3(round.x * x, y, round.y * z), new Vector3(Mathf.Sin(angle) / x * z, slope * z / x, Mathf.Cos(angle)).normalized,
                        color, new Vector3((int)BodyPart.Pelvis, (int)BodyPart.Chest, chest));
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
            int middle = points.Count;
            for (int side = -1; side <= TrunkSides; side++)
            {
                Vector2 round = side < 0 ? Vector2.zero : Rounded(side * 2f * Mathf.PI / TrunkSides);
                points.Add(new Vector3(round.x * x, y, round.y * z), new Vector3(0f, up, 0f), color, new Vector3((int)BodyPart.Pelvis, (int)BodyPart.Chest, chest));
            }
            for (int side = 0; side < TrunkSides; side++)
                points.AddTriangle(middle, middle + side + 1, middle + side + 2);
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
            int first = points.Count;
            Vector3 normal = Vector3.Cross(right, up).normalized;
            for (int i = 0; i < 4; i++)
                points.Add(middle + right * (i % 2 * 2 - 1) + up * (i / 2 * 2 - 1), normal, Buckle, (int)BodyPart.Pelvis);
            points.AddTriangle(first, first + 1, first + 2);
            points.AddTriangle(first + 2, first + 1, first + 3);
        }

        // The parts of an arm overlap with round ends, so an elbow bends without a gap.
        static void AddArm(Points points, BodyPart upperArm)
        {
            int part = (int)upperArm;
            AddLimb(points, part, 0f, ArmPose.UpperArm, 0.06f, 0.044f, Shirt, Shirt);
            AddLimb(points, part + 1, 0f, ArmPose.Forearm - 0.045f, 0.044f, 0.034f, Shirt, Shirt);
            AddLimb(points, part + 1, ArmPose.Forearm - 0.045f, ArmPose.Forearm - 0.01f, 0.037f, 0.036f, Cuff, Cuff, 0.3f);
            float ring = (RingMiddle - ArmPose.HandToWrist).magnitude;
            AddLimb(points, part + 2, 0f, ring - RingOutside + 0.01f, 0.024f, 0.022f, Skin, Skin);
            AddRing(points, part + 2, ring);
        }

        // Lies flat around y and opens along z.
        static void AddRing(Points points, int part, float middle)
        {
            const int cornerPoints = 3;
            const int stride = 4 * cornerPoints + 1;
            int first = points.Count;
            for (int step = 0; step <= RingSteps; step++)
            {
                float angle = Mathf.Lerp(RingOpening, 360f - RingOpening, (float)step / RingSteps) * Mathf.Deg2Rad;
                var outwards = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                for (int i = 0; i < stride; i++)
                {
                    int corner = i / cornerPoints % 4;
                    float turn = (corner * 90f + i % cornerPoints * 90f / (cornerPoints - 1)) * Mathf.Deg2Rad;
                    var round = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                    float radius = (corner == 0 || corner == 3 ? RingOutside - RingBevel : RingInside + RingBevel) + round.x * RingBevel;
                    float height = (corner < 2 ? 1f : -1f) * (RingHalfHeight - RingBevel) + round.y * RingBevel;
                    points.Add(outwards * radius + new Vector3(0f, height, middle), outwards * round.x + Vector3.up * round.y, Skin, part);
                }
            }
            AddRings(points, first, RingSteps + 1, stride - 1);
            AddRingEnd(points, first, stride, part);
            AddRingEnd(points, first + RingSteps * stride, stride, part);
        }

        static void AddRingEnd(Points points, int from, int stride, int part)
        {
            int first = points.Count;
            Vector3 out0 = points.Positions[from];
            Vector3 normal = Vector3.Cross(points.Positions[from + stride / 3] - out0, points.Positions[from + stride * 2 / 3] - out0).normalized;
            // Out of the ring, towards the opening.
            if (normal.z < 0f)
                normal = -normal;
            for (int i = 0; i < stride - 1; i++)
                points.Add(points.Positions[from + i], normal, Skin, part);
            for (int i = 1; i < stride - 2; i++)
                points.AddTriangle(first, first + i, first + i + 1);
        }

        static void AddHead(Points points)
        {
            const int part = (int)BodyPart.Head;
            var middle = new Vector3(0f, 0f, -HeadBehindEyes);
            int first = points.Count;
            for (int ring = 0; ring < Head.Length; ring++)
            {
                var (y, radius, group) = Head[ring];
                int below = ring > 0 && Head[ring - 1].group == group ? ring - 1 : ring;
                int above = ring < Head.Length - 1 && Head[ring + 1].group == group ? ring + 1 : ring;
                var slope = new Vector2(Head[above].y - Head[below].y, Head[below].radius - Head[above].radius).normalized;
                for (int side = 0; side <= TrunkSides; side++)
                {
                    float angle = side * 2f * Mathf.PI / TrunkSides;
                    var outwards = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
                    points.Add(middle + outwards * radius + new Vector3(0f, y, 0f), outwards * slope.x + Vector3.up * slope.y, Skin, part);
                }
            }
            AddRings(points, first, Head.Length, TrunkSides);

            for (float side = -1f; side < 2f; side += 2f)
            {
                int eye = points.Count;
                AddInk(points, side * 0.032f, 0f);
                for (int i = 0; i <= FaceSteps; i++)
                {
                    float angle = i * 2f * Mathf.PI / FaceSteps;
                    AddInk(points, side * 0.032f + Mathf.Cos(angle) * 0.011f, Mathf.Sin(angle) * 0.013f);
                    if (i > 0)
                        points.AddTriangle(eye, eye + i, eye + i + 1);
                }
            }
            int smile = points.Count;
            for (int i = 0; i <= FaceSteps; i++)
            {
                float across = 2f * i / FaceSteps - 1f;
                float y = -0.056f + 0.016f * across * across;
                AddInk(points, across * 0.036f, y - 0.003f);
                AddInk(points, across * 0.036f, y + 0.003f);
            }
            AddRings(points, smile, FaceSteps + 1, 1);
        }

        // Painted on the front of the head.
        static void AddInk(Points points, float x, float y)
        {
            const float radius = HeadRadius + 0.0015f;
            var outwards = new Vector3(x, 0f, Mathf.Sqrt(radius * radius - x * x));
            points.Add(outwards + new Vector3(0f, y, -HeadBehindEyes), outwards / radius, Ink, (int)BodyPart.Head);
        }

        // A tapered tube with a round cap at each end. Flat: how far the caps reach, as a share of the radius.
        static void AddLimb(Points points, int part, float from, float to, float startRadius, float endRadius, Color start, Color end, float flat = 1f)
        {
            int first = points.Count;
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
                    points.Add(outwards * around + new Vector3(0f, 0f, z), (outwards * Mathf.Cos(pitch) + new Vector3(0f, 0f, Mathf.Sin(pitch) / flat)).normalized,
                        atEnd ? end : start, part);
                }
            }
            AddRings(points, first, rings, LimbSides);
        }

        static void AddRings(Points points, int first, int rings, int sides)
        {
            int stride = sides + 1;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = first + ring * stride + side;
                    int b = a + stride;
                    // At the tip of a cap, or between two rings in one place, there is nothing to fill.
                    if (!Same(points, a, a + 1) && !Same(points, a, b))
                        points.AddTriangle(a, a + 1, b);
                    if (!Same(points, b, b + 1) && !Same(points, a + 1, b + 1))
                        points.AddTriangle(a + 1, b, b + 1);
                }
            }
        }

        static bool Same(Points points, int a, int b) => (points.Positions[a] - points.Positions[b]).sqrMagnitude < 1e-12f;
    }
}
