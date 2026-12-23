using UnityEngine;

namespace VrBaseline.Player
{
    // A gloved hand of natural size around the controller. Described for the right hand as seen from the controller's
    // pointing pose, and built in the space of the hand part, which starts at the wrist. The index finger lies on the
    // trigger and straightens at its middle joint; the other three wrap around the handle and turn together.
    internal static class GloveShape
    {
        const int Sides = 12;
        const int CapRings = 3;
        const int Steps = 3;
        // How far the fingers stand off while their button is not pressed.
        const float IndexOpening = 9f;
        const float FingersOpening = 24f;

        static readonly Color Glove = new Color(0.25f, 0.265f, 0.31f);

        // The handle of the controller, and the direction from it to the side the fingers go around.
        static readonly Vector3 HandleTop = new Vector3(0f, -0.012f, -0.055f);
        static readonly Vector3 Handle = new Vector3(0f, -0.497f, -0.868f);
        static readonly Vector3 Below = new Vector3(0f, -0.868f, 0.497f);
        // Where the finger is when the trigger is let go.
        static readonly Vector3 TriggerFront = new Vector3(0f, -0.45f, 0.89f);

        static readonly Vector3 IndexJoint = new Vector3(0.0335f, -0.0225f, -0.043f);
        static readonly Vector3 IndexTip = new Vector3(0.003f, -0.0285f, -0.0165f);
        static readonly Vector3 Knuckles = Around(0f, -4f, 0.031f);

        struct Ring
        {
            public Vector3 Middle;
            // Half of its size along the wide direction, and across it.
            public float Wide;
            public float Deep;

            public Ring(Vector3 middle, float wide, float deep)
            {
                Middle = middle;
                Wide = wide;
                Deep = deep;
            }
        }

        // The hand, the index finger and the other fingers are three parts that follow each other. Side: -1 left, 1 right.
        public static void Add(BodyPoints points, BodyPart hand, float side)
        {
            int part = (int)hand;
            Vector3 across = (Vector3.right + Below).normalized;
            AddTube(points, part, side, across,
                new Ring(ArmPose.HandToWrist, 0.027f, 0.025f),
                new Ring(Around(0.074f, -48f, 0.026f), 0.029f, 0.019f),
                new Ring(Around(0.044f, -44f, 0.031f), 0.03f, 0.0165f),
                new Ring(Around(0.014f, -38f, 0.031f), 0.026f, 0.0135f));
            // The thumb rests beside the stick.
            AddTube(points, part, side, Vector3.right,
                new Ring(Around(0.058f, -62f, 0.034f), 0.015f, 0.014f),
                new Ring(new Vector3(0.0285f, 0.0015f, -0.077f), 0.0125f, 0.012f),
                new Ring(new Vector3(0.0275f, 0.0095f, -0.056f), 0.0105f, 0.01f),
                new Ring(new Vector3(0.0215f, 0.0115f, -0.041f), 0.0095f, 0.0085f));
            AddTube(points, part + 1, side, Below,
                new Ring(Around(0.01f, -6f, 0.031f), 0.0112f, 0.0112f),
                new Ring(IndexJoint, 0.0103f, 0.0103f),
                new Ring(new Vector3(0.0225f, -0.0295f, -0.0245f), 0.0098f, 0.0098f),
                new Ring(IndexTip, 0.0087f, 0.0087f));
            for (int i = 0; i < 3; i++)
            {
                float along = 0.03f + i * 0.0188f;
                float radius = 0.0104f - i * 0.0007f;
                AddTube(points, part + 2, side, Handle,
                    new Ring(Around(along, -4f, 0.031f), radius * 1.07f, radius * 1.07f),
                    new Ring(Around(along, 58f, 0.0305f), radius, radius),
                    new Ring(Around(along, 118f, 0.0285f), radius * 0.97f, radius * 0.97f),
                    new Ring(Around(along, 176f, 0.0265f), radius * 0.88f, radius * 0.88f));
            }
        }

        // From the finger part to the hand part. Closed: 1 while the button is pressed.
        public static Matrix4x4 Index(float side, float closed) =>
            Hinge(side, IndexJoint, Vector3.Cross(IndexTip - IndexJoint, TriggerFront), IndexOpening * (1f - closed));

        public static Matrix4x4 Fingers(float side, float closed) =>
            Hinge(side, Knuckles, Vector3.Cross(Vector3.left, Below), FingersOpening * (1f - closed));

        static Matrix4x4 Hinge(float side, Vector3 at, Vector3 axis, float angle)
        {
            Vector3 place = Place(at, side);
            // An axis seen in a mirror turns the other way around.
            Quaternion turn = Quaternion.AngleAxis(angle * side, Turned(axis, side));
            return Matrix4x4.TRS(place - turn * place, turn, Vector3.one);
        }

        // A point beside the handle: how far from its top, at which angle from the palm's side to below, how far out.
        static Vector3 Around(float along, float degrees, float distance)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return HandleTop + Handle * along + (Vector3.right * Mathf.Cos(angle) + Below * Mathf.Sin(angle)) * distance;
        }

        static Vector3 Place(Vector3 point, float side) => Turned(point - ArmPose.HandToWrist, side);

        static Vector3 Turned(Vector3 direction, float side)
        {
            direction.x *= side;
            return Quaternion.Inverse(BodyMesh.HandTurn) * direction;
        }

        // A smooth tube through the rings, with round ends.
        static void AddTube(BodyPoints points, int part, float side, Vector3 wide, params Ring[] path)
        {
            int first = points.Count;
            int last = (path.Length - 1) * Steps;
            for (int i = -CapRings; i <= last + CapRings; i++)
            {
                float at = Mathf.Clamp(i, 0, last) / (float)Steps;
                Ring ring = Between(path, at);
                Vector3 way = (Between(path, at + 0.05f).Middle - Between(path, at - 0.05f).Middle).normalized;
                Vector3 x = Vector3.ProjectOnPlane(wide, way).normalized;
                Vector3 y = Vector3.Cross(way, x);
                // 0 along the tube, up to a quarter turn at the tip of a cap.
                float pitch = (i < 0 ? i : Mathf.Max(0, i - last)) * 0.5f * Mathf.PI / CapRings;
                float round = Mathf.Cos(pitch);
                float tip = Mathf.Sin(pitch);
                Vector3 middle = ring.Middle + way * (tip * ring.Deep);
                for (int s = 0; s <= Sides; s++)
                {
                    float angle = s * 2f * Mathf.PI / Sides;
                    float cos = Mathf.Cos(angle);
                    float sin = Mathf.Sin(angle);
                    Vector3 position = middle + (x * (cos * ring.Wide) + y * (sin * ring.Deep)) * round;
                    Vector3 normal = (x * (cos / ring.Wide) + y * (sin / ring.Deep)) * round + way * (tip / ring.Deep);
                    points.Add(Place(position, side), Turned(normal, side).normalized, Glove, part);
                }
            }
            points.AddRings(first, last + 2 * CapRings + 1, Sides);
        }

        // A Catmull-Rom curve; it goes straight on beyond its ends.
        static Ring Between(Ring[] path, float at)
        {
            int from = Mathf.Clamp((int)at, 0, path.Length - 2);
            float t = at - from;
            Ring b = path[from];
            Ring c = path[from + 1];
            Vector3 before = from > 0 ? path[from - 1].Middle : 2f * b.Middle - c.Middle;
            Vector3 after = from < path.Length - 2 ? path[from + 2].Middle : 2f * c.Middle - b.Middle;
            Vector3 middle = 0.5f * (2f * b.Middle + (c.Middle - before) * t + (2f * before - 5f * b.Middle + 4f * c.Middle - after) * (t * t)
                + (3f * b.Middle - before - 3f * c.Middle + after) * (t * t * t));
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            return new Ring(middle, Mathf.Lerp(b.Wide, c.Wide, smooth), Mathf.Lerp(b.Deep, c.Deep, smooth));
        }
    }
}
