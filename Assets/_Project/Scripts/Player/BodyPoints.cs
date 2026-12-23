using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // The points of the body mesh while it is being built.
    internal class BodyPoints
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

        bool Same(int a, int b) => (Positions[a] - Positions[b]).sqrMagnitude < 1e-12f;
    }
}
