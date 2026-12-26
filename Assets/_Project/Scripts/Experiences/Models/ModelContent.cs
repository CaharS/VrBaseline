using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Experiences.Models
{
    // What was read from a model file, before anything of it is given to Unity. Centred, in metres.
    public sealed class ModelContent
    {
        public Vector3[] vertices;
        public Vector3[] normals;
        public Vector2[] uvs;
        public List<ModelSurface> surfaces = new List<ModelSurface>();
        // The triangles of each surface.
        public List<int[]> triangles = new List<int[]>();
        // PNG or JPEG. Empty for one that cannot be shown.
        public List<ArraySegment<byte>> pictures = new List<ArraySegment<byte>>();
        public Color32[] palette = Array.Empty<Color32>();
        public Vector3 size;
        // What it is while it falls or is held; null for something flat.
        public Vector3[] hull;

        public int CountTriangles()
        {
            int count = 0;
            foreach (int[] part in triangles)
                count += part.Length / 3;
            return count;
        }
    }
}
