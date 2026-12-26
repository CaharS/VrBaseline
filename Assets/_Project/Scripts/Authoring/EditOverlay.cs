using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VrBaseline.Experiences;
using Object = UnityEngine.Object;

namespace VrBaseline.Authoring
{
    // Boxes around objects and the handles and arrows on them, seen through everything, and the grid and cables, which are not.
    // Drawn as one mesh. Lines look equally thin from anywhere.
    public sealed class EditOverlay : IDisposable
    {
        const float LineWidth = 0.0018f;
        const float HandleSize = 0.011f;
        const float ShaftRadius = 0.5f;
        const int TipCorners = 6;
        const float TipRadius = 1.6f;
        const int StartCorners = 24;
        const float StartRadius = 0.35f;
        const float StartHeight = 1.7f;

        static readonly int s_ZTestId = Shader.PropertyToID("_ZTest");
        static readonly int[] s_Edges = { 0, 1, 2, 3, 4, 5, 6, 7, 0, 2, 1, 3, 4, 6, 5, 7, 0, 4, 1, 5, 2, 6, 3, 7 };
        // Outward faces of a box with corners numbered as in ObjectBounds.Corner.
        static readonly int[] s_Faces =
        {
            0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4,
            2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5,
        };

        readonly List<Vector3> _vertices = new List<Vector3>(512);
        readonly List<Color32> _colors = new List<Color32>(512);
        readonly List<int> _onTop = new List<int>(2048);
        readonly List<int> _inWorld = new List<int>(2048);
        readonly Vector3[] _corners = new Vector3[8];
        readonly Mesh _mesh;
        readonly GameObject _target;
        readonly Material _worldMaterial;
        List<int> _triangles;
        Vector3 _eye;

        public EditOverlay(Material material)
        {
            _mesh = new Mesh { name = "Edit Overlay" };
            _mesh.MarkDynamic();
            // A tool and not a part of the experience: covers do not show this layer.
            _target = new GameObject("Edit Overlay") { layer = LayerMask.NameToLayer("UI") };
            _target.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var renderer = _target.AddComponent<MeshRenderer>();
            _worldMaterial = new Material(material);
            _worldMaterial.SetFloat(s_ZTestId, (float)CompareFunction.LessEqual);
            // In the order of the parts of the mesh.
            renderer.sharedMaterials = new[] { _worldMaterial, material };
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Dispose()
        {
            Object.Destroy(_target);
            Object.Destroy(_mesh);
            Object.Destroy(_worldMaterial);
        }

        public static float HandleSizeAt(float distance) => HandleSize * distance;

        public void Begin(Vector3 eye)
        {
            _eye = eye;
            _vertices.Clear();
            _colors.Clear();
            _onTop.Clear();
            _inWorld.Clear();
            _triangles = _onTop;
        }

        public void AddBox(Matrix4x4 toWorld, in Bounds bounds, Color32 color)
        {
            for (int i = 0; i < 8; i++)
                _corners[i] = toWorld.MultiplyPoint3x4(ObjectBounds.Corner(bounds, i));
            for (int i = 0; i < s_Edges.Length; i += 2)
                AddLine(_corners[s_Edges[i]], _corners[s_Edges[i + 1]], color);
        }

        // Where the player starts: a ring to stand in, an arrow in the direction they look, and their height.
        public void AddStart(Vector3 position, float facing, Color32 color)
        {
            Quaternion turn = Quaternion.Euler(0f, facing, 0f);
            // Just above the ground, or it would flicker.
            position.y += 0.01f;
            Vector3 last = position + turn * new Vector3(0f, 0f, StartRadius);
            for (int i = 1; i <= StartCorners; i++)
            {
                Vector3 next = position + turn * Quaternion.Euler(0f, i * 360f / StartCorners, 0f) * new Vector3(0f, 0f, StartRadius);
                AddLine(last, next, color);
                last = next;
            }
            Vector3 tip = position + turn * new Vector3(0f, 0f, StartRadius * 2.2f);
            AddLine(position, tip, color);
            AddLine(tip, position + turn * new Vector3(-0.15f, 0f, StartRadius * 1.6f), color);
            AddLine(tip, position + turn * new Vector3(0.15f, 0f, StartRadius * 1.6f), color);
            AddLine(position, position + Vector3.up * StartHeight, color);
        }

        public void AddHandle(Vector3 position, Quaternion rotation, float size, Color32 color)
        {
            int first = _vertices.Count;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) != 0 ? 1f : -1f, (i & 2) != 0 ? 1f : -1f, (i & 4) != 0 ? 1f : -1f);
                Add(position + rotation * corner * size, color);
            }
            AddFaces(first);
        }

        // Size is that of a cube seen from the same place.
        public void AddArrow(Vector3 origin, Vector3 direction, float length, float size, Color32 color)
        {
            Vector3 end = origin + direction * length;
            Vector3 neck = end - direction * (size * MoveArrows.TipLength);
            Vector3 thick = origin + direction * (length * MoveArrows.ShaftStart);
            AddLine(origin, thick, color);
            AddBar(thick, neck, direction, size * ShaftRadius, size * ShaftRadius, color, color);
            AddTip(neck, end, direction, size, color);
        }

        void AddTip(Vector3 neck, Vector3 end, Vector3 direction, float size, Color32 color)
        {
            Vector3 side = Vector3.Cross(direction, Mathf.Abs(direction.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            int first = _vertices.Count;
            Add(end, color);
            Add(neck, color);
            for (int i = 0; i < TipCorners; i++)
                Add(neck + Quaternion.AngleAxis(i * 360f / TipCorners, direction) * side * (size * TipRadius), color);
            for (int i = 0; i < TipCorners; i++)
            {
                int corner = first + 2 + i;
                int next = first + 2 + (i + 1) % TipCorners;
                AddTriangle(first, corner, next);
                AddTriangle(first + 1, next, corner);
            }
        }

        void AddTriangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        // Gone at its far end, and hidden behind things like a part of the world.
        public void AddFading(Vector3 from, Vector3 to, Color32 color)
        {
            Color32 end = color;
            end.a = 0;
            _triangles = _inWorld;
            AddPiece(from, to, to - from, color, end);
            _triangles = _onTop;
        }

        // One piece of a cable, hidden behind things. The width is in those of a line.
        public void AddCable(Vector3 from, Vector3 to, float width, Color32 color)
        {
            float half = LineWidth * 0.5f * width;
            _triangles = _inWorld;
            AddBar(from, to, to - from, half * Vector3.Distance(_eye, from), half * Vector3.Distance(_eye, to), color, color);
            _triangles = _onTop;
        }

        // Points along the cable.
        public void AddCableTip(Vector3 position, Vector3 direction, float size, Color32 color)
        {
            _triangles = _inWorld;
            AddTip(position - direction * (size * MoveArrows.TipLength * 0.5f), position + direction * (size * MoveArrows.TipLength * 0.5f), direction, size, color);
            _triangles = _onTop;
        }

        public void End()
        {
            _mesh.Clear();
            _mesh.SetVertices(_vertices);
            _mesh.SetColors(_colors);
            _mesh.subMeshCount = 2;
            _mesh.SetTriangles(_inWorld, 0, false);
            _mesh.SetTriangles(_onTop, 1, false);
            // Never culled: it is empty when there is nothing to see.
            _mesh.bounds = new Bounds(_eye, Vector3.one * 10000f);
            _target.SetActive(_vertices.Count > 0);
        }

        void AddLine(Vector3 from, Vector3 to, Color32 color)
        {
            Vector3 along = to - from;
            if (along.sqrMagnitude < 1e-10f)
                return;
            // The width follows the distance only at the ends, so a line passing by the eye gets one more there.
            float nearest = Vector3.Dot(_eye - from, along) / along.sqrMagnitude;
            if (nearest > 0.02f && nearest < 0.98f)
            {
                Vector3 middle = from + along * nearest;
                AddPiece(from, middle, along, color, color);
                AddPiece(middle, to, along, color, color);
            }
            else
            {
                AddPiece(from, to, along, color, color);
            }
        }

        void AddPiece(Vector3 from, Vector3 to, Vector3 along, Color32 color, Color32 endColor) =>
            AddBar(from, to, along, LineWidth * 0.5f * Vector3.Distance(_eye, from), LineWidth * 0.5f * Vector3.Distance(_eye, to), color, endColor);

        // Start and end are half the width there.
        void AddBar(Vector3 from, Vector3 to, Vector3 along, float start, float end, Color32 color, Color32 endColor)
        {
            Vector3 side = Vector3.Cross(along, Mathf.Abs(along.y) > along.magnitude * 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 up = Vector3.Cross(along, side).normalized;
            int first = _vertices.Count;
            for (int i = 0; i < 8; i++)
            {
                bool far = (i & 4) != 0;
                Vector3 offset = side * ((i & 1) != 0 ? 1f : -1f) + up * ((i & 2) != 0 ? 1f : -1f);
                Add((far ? to : from) + offset * (far ? end : start), far ? endColor : color);
            }
            AddFaces(first);
        }

        void Add(Vector3 position, Color32 color)
        {
            _vertices.Add(position);
            _colors.Add(color);
        }

        void AddFaces(int first)
        {
            for (int i = 0; i < s_Faces.Length; i++)
                _triangles.Add(first + s_Faces[i]);
        }
    }
}
