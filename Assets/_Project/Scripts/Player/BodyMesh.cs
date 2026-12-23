using UnityEngine;
using Ring = VrBaseline.Player.BodyPoints.Ring;

namespace VrBaseline.Player
{
    // Builds the whole body as one mesh. Every point knows the part it moves with, and the shader puts it there.
    // The trunk is modelled around the middle of the belt; a limb part starts at 0 and points along z, a foot starts
    // at its ankle. A hand is seen from its controller, and the head, only for mirrors, starts at the eyes.
    public static class BodyMesh
    {
        public const int PartCount = (int)BodyPart.Head + 1;
        public const int ColorCount = (int)BodyColor.Head + 1;

        const int TrunkSides = 24;
        const int FootSides = 18;
        const int HeadRings = 14;
        const int FaceSteps = 10;
        // Of a ring that closes a shape.
        const float Tip = 0.0005f;

        // A ball right on the shoulders, large enough to need no neck.
        const float HeadRadius = 0.13f;
        static readonly Vector3 HeadMiddle = new Vector3(0f, -0.045f, -0.1f);

        static readonly BodyPaint Shirt = new BodyPaint(BodyColor.Shirt);
        static readonly BodyPaint Cuff = new BodyPaint(BodyColor.Shirt, 0.68f);
        static readonly BodyPaint Trousers = new BodyPaint(BodyColor.Trousers);
        static readonly BodyPaint Hem = new BodyPaint(BodyColor.Trousers, 0.75f);
        static readonly BodyPaint Skin = new BodyPaint(BodyColor.Head);
        static readonly Color Leather = new Color(0.25f, 0.15f, 0.08f);
        static readonly Color Metal = new Color(0.75f, 0.65f, 0.4f);
        static readonly Color Shoe = new Color(0.3f, 0.2f, 0.13f);
        static readonly Color Sole = new Color(0.11f, 0.1f, 0.1f);
        static readonly Color Ink = new Color(0.08f, 0.07f, 0.07f);

        static readonly Ring[] Trunk =
        {
            new Ring(-0.125f, Tip, Tip, Trousers),
            new Ring(-0.125f, 0.09f, 0.06f, Trousers),
            new Ring(-0.11f, 0.145f, 0.1f, Trousers),
            new Ring(-0.075f, 0.176f, 0.124f, Trousers),
            new Ring(-0.024f, 0.183f, 0.13f, Trousers),
            new Ring(0f, 0.183f, 0.13f, Trousers),
            new Ring(0f, 0.183f, 0.13f, Shirt),
            new Ring(0.024f, 0.182f, 0.129f, Shirt),
            new Ring(0.1f, 0.17f, 0.117f, Shirt),
            new Ring(0.19f, 0.168f, 0.112f, Shirt),
            new Ring(0.29f, 0.178f, 0.112f, Shirt),
            new Ring(0.37f, 0.188f, 0.106f, Shirt),
            new Ring(0.42f, 0.188f, 0.095f, Shirt),
            new Ring(0.455f, 0.172f, 0.082f, Shirt),
            new Ring(0.48f, 0.13f, 0.07f, Shirt),
            new Ring(0.494f, 0.076f, 0.06f, Shirt),
            new Ring(0.494f, 0.076f, 0.06f, Cuff),
            new Ring(0.506f, 0.062f, 0.05f, Cuff),
            new Ring(0.506f, 0.062f, 0.05f, Cuff),
            new Ring(0.506f, Tip, Tip, Cuff),
        };

        // A closed band: a body without a trunk still wears it.
        static readonly Ring[] Belt =
        {
            new Ring(-0.022f, 0.178f, 0.125f, Leather),
            new Ring(-0.022f, 0.19f, 0.137f, Leather),
            new Ring(-0.022f, 0.19f, 0.137f, Leather),
            new Ring(0.022f, 0.189f, 0.136f, Leather),
            new Ring(0.022f, 0.189f, 0.136f, Leather),
            new Ring(0.022f, 0.177f, 0.124f, Leather),
            new Ring(0.022f, 0.177f, 0.124f, Leather),
            new Ring(-0.022f, 0.178f, 0.125f, Leather),
        };

        static readonly Ring[] Foot =
        {
            new Ring(-0.075f, Tip, Tip, Sole, 0.045f),
            new Ring(-0.075f, 0.04f, 0.112f, Sole, 0.045f),
            new Ring(-0.075f, 0.04f, 0.112f, Sole, 0.045f),
            new Ring(-0.07f, 0.046f, 0.12f, Sole, 0.045f),
            new Ring(-0.055f, 0.047f, 0.121f, Sole, 0.045f),
            new Ring(-0.055f, 0.045f, 0.118f, Shoe, 0.045f),
            new Ring(-0.035f, 0.045f, 0.113f, Shoe, 0.041f),
            new Ring(-0.015f, 0.043f, 0.092f, Shoe, 0.022f),
            new Ring(0.005f, 0.04f, 0.065f, Shoe, 0.002f),
            new Ring(0.03f, 0.038f, 0.044f, Shoe, -0.005f),
            new Ring(0.045f, Tip, Tip, Shoe, -0.005f),
        };

        public static Mesh Create()
        {
            var points = new BodyPoints();
            points.AddStack(Trunk, TrunkSides, (int)BodyPart.Pelvis, (int)BodyPart.Chest, y => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.26f, y)));
            points.AddStack(Belt, TrunkSides, (int)BodyPart.Belt);
            AddBuckle(points);
            AddArm(points, (int)BodyPart.LeftUpperArm, -1f);
            AddArm(points, (int)BodyPart.RightUpperArm, 1f);
            AddLeg(points, (int)BodyPart.LeftThigh);
            AddLeg(points, (int)BodyPart.RightThigh);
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

        static void AddBuckle(BodyPoints points)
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
        static void AddFace(BodyPoints points, Vector3 middle, Vector3 right, Vector3 up)
        {
            int first = points.Count;
            Vector3 normal = Vector3.Cross(right, up).normalized;
            for (int i = 0; i < 4; i++)
                points.Add(middle + right * (i % 2 * 2 - 1) + up * (i / 2 * 2 - 1), normal, Metal, (int)BodyPart.Belt);
            points.AddTriangle(first, first + 1, first + 2);
            points.AddTriangle(first + 2, first + 1, first + 3);
        }

        // The parts of a limb overlap with round ends, so an elbow or a knee bends without a gap.
        static void AddArm(BodyPoints points, int part, float side)
        {
            points.AddLimb(part, 0f, ArmPose.UpperArm, 0.06f, 0.044f, Shirt);
            points.AddLimb(part + 1, 0f, ArmPose.Forearm - 0.045f, 0.044f, 0.034f, Shirt);
            points.AddLimb(part + 1, ArmPose.Forearm - 0.045f, ArmPose.Forearm - 0.01f, 0.037f, 0.036f, Cuff, 0.3f);
            HandShape.Add(points, part + 2, side);
        }

        static void AddLeg(BodyPoints points, int part)
        {
            points.AddLimb(part, 0f, LegPose.Thigh, 0.09f, 0.062f, Trousers);
            points.AddLimb(part + 1, 0f, LegPose.Shin - 0.05f, 0.062f, 0.05f, Trousers);
            points.AddLimb(part + 1, LegPose.Shin - 0.05f, LegPose.Shin - 0.005f, 0.054f, 0.055f, Hem, 0.2f);
            points.AddStack(Foot, FootSides, part + 2);
        }

        static void AddHead(BodyPoints points)
        {
            int first = points.Count;
            for (int ring = 0; ring <= HeadRings; ring++)
            {
                float pitch = ((float)ring / HeadRings - 0.5f) * Mathf.PI;
                for (int side = 0; side <= TrunkSides; side++)
                {
                    float angle = side * 2f * Mathf.PI / TrunkSides;
                    var outwards = new Vector3(Mathf.Sin(angle) * Mathf.Cos(pitch), Mathf.Sin(pitch), Mathf.Cos(angle) * Mathf.Cos(pitch));
                    points.Add(HeadMiddle + outwards * HeadRadius, outwards, Skin, (int)BodyPart.Head);
                }
            }
            points.AddRings(first, HeadRings + 1, TrunkSides);

            for (float side = -1f; side < 2f; side += 2f)
            {
                int eye = points.Count;
                AddInk(points, side * 0.042f, 0f);
                for (int i = 0; i <= FaceSteps; i++)
                {
                    float angle = i * 2f * Mathf.PI / FaceSteps;
                    AddInk(points, side * 0.042f + Mathf.Cos(angle) * 0.013f, Mathf.Sin(angle) * 0.016f);
                    if (i > 0)
                        points.AddTriangle(eye, eye + i, eye + i + 1);
                }
            }
            int smile = points.Count;
            for (int i = 0; i <= FaceSteps; i++)
            {
                float across = 2f * i / FaceSteps - 1f;
                float y = -0.075f + 0.02f * across * across;
                AddInk(points, across * 0.046f, y - 0.004f);
                AddInk(points, across * 0.046f, y + 0.004f);
            }
            points.AddRings(smile, FaceSteps + 1, 1);
        }

        // Painted on the front of the head.
        static void AddInk(BodyPoints points, float x, float y)
        {
            const float radius = HeadRadius + 0.0015f;
            y -= HeadMiddle.y;
            var outwards = new Vector3(x, y, Mathf.Sqrt(radius * radius - x * x - y * y));
            points.Add(HeadMiddle + outwards, outwards / radius, Ink, (int)BodyPart.Head);
        }
    }
}
