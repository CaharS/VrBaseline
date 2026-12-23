using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // The points of the body mesh while it is being built, and the shapes it is made of.
    internal class BodyPoints
    {
        // A level cut through a shape: height, half width, half depth and how far its middle lies ahead. Two in the
        // same place make a hard edge or a change of paint.
        public readonly struct Ring
        {
            public readonly float Y, X, Z, Ahead;
            public readonly BodyPaint Paint;

            public Ring(float y, float x, float z, BodyPaint paint, float ahead = 0f)
            {
                Y = y;
                X = x;
                Z = z;
                Ahead = ahead;
                Paint = paint;
            }

            public bool JoinsSmoothly(in Ring other) =>
                Paint.Matches(other.Paint) && (Y != other.Y || X != other.X || Z != other.Z || Ahead != other.Ahead);
        }

        const int CapRings = 4;
        const int LimbSides = 14;

        public readonly List<Vector3> Positions = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        // First part, second part, share of the second one, and which of the player's colours.
        public readonly List<Vector4> Parts = new List<Vector4>();
        public readonly List<int> Triangles = new List<int>();

        public int Count => Positions.Count;

        public void Add(Vector3 position, Vector3 normal, BodyPaint paint, int part) => Add(position, normal, paint, part, part, 0f);

        void Add(Vector3 position, Vector3 normal, BodyPaint paint, int part, int secondPart, float share)
        {
            Positions.Add(position);
            Normals.Add(normal);
            Colors.Add(paint.Shade.linear);
            Parts.Add(new Vector4(part, secondPart, share, (int)paint.Of));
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

        // Fills the surface between rings of points that follow each other, each closed by a repeated point.
        public void AddRings(int first, int rings, int sides)
        {
            int stride = sides + 1;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = first + ring * stride + side;
                    int b = a + stride;
                    // At the tip of a cap, or between two rings in one place, there is nothing to fill.
                    if (!Same(a, a + 1) && !Same(a, b))
                        AddTriangle(a, a + 1, b);
                    if (!Same(b, b + 1) && !Same(a + 1, b + 1))
                        AddTriangle(a + 1, b, b + 1);
                }
            }
        }

        // A shape of level rings. They follow its outline from the middle of the bottom, up the outside, to the middle
        // of the top. Share: how much a height moves with the second part.
        public void AddStack(Ring[] rings, int sides, int part, int secondPart = 0, Func<float, float> share = null)
        {
            int first = Count;
            for (int i = 0; i < rings.Length; i++)
            {
                Ring ring = rings[i];
                Ring below = i > 0 && ring.JoinsSmoothly(rings[i - 1]) ? rings[i - 1] : ring;
                Ring above = i < rings.Length - 1 && ring.JoinsSmoothly(rings[i + 1]) ? rings[i + 1] : ring;
                float moves = share != null ? share(ring.Y) : 0f;
                for (int side = 0; side <= sides; side++)
                {
                    float angle = side * 2f * Mathf.PI / sides;
                    Vector3 around = On(ring, angle + 0.05f) - On(ring, angle - 0.05f);
                    Vector3 up = On(above, angle) - On(below, angle);
                    Add(On(ring, angle), Vector3.Cross(around, up).normalized, ring.Paint, part, secondPart, moves);
                }
            }
            AddRings(first, rings.Length, sides);
        }

        // A little squarer than an ellipse. Clockwise from the front, seen from above.
        static Vector3 On(in Ring ring, float angle)
        {
            float x = Mathf.Sin(angle);
            float z = Mathf.Cos(angle);
            return new Vector3(Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.85f) * ring.X, ring.Y,
                Mathf.Sign(z) * Mathf.Pow(Mathf.Abs(z), 0.85f) * ring.Z + ring.Ahead);
        }

        // A tapered tube along z with a round cap at each end. Flat: how far the caps reach, as a share of the radius.
        public void AddLimb(int part, float from, float to, float startRadius, float endRadius, BodyPaint paint, float flat = 1f)
        {
            int first = Count;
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
                    Add(outwards * around + new Vector3(0f, 0f, z), (outwards * Mathf.Cos(pitch) + new Vector3(0f, 0f, Mathf.Sin(pitch) / flat)).normalized, paint, part);
                }
            }
            AddRings(first, rings, LimbSides);
        }

        bool Same(int a, int b) => (Positions[a] - Positions[b]).sqrMagnitude < 1e-12f;
    }
}
