using System.Collections.Generic;
using TMPro;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Draws tagged objects once more where something else hides them.
    sealed class XRayView
    {
        const string AnyTag = "all";
        // Objects come and go while playing.
        const float LookEvery = 0.5f;
        const int MostShapes = 80;

        readonly List<MeshFilter> _shapes = new List<MeshFilter>();
        readonly List<MeshFilter> _found = new List<MeshFilter>();
        float _nextLook;

        public int Count => _shapes.Count;

        public void Clear()
        {
            _shapes.Clear();
            _nextLook = 0f;
        }

        public void Draw(string[] tags, Material material, Camera camera)
        {
            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + LookEvery;
                Collect(tags);
            }
            var look = new RenderParams(material) { camera = camera };
            for (int i = 0; i < _shapes.Count; i++)
            {
                MeshFilter shape = _shapes[i];
                if (shape == null || !shape.gameObject.activeInHierarchy)
                    continue;
                Mesh mesh = shape.sharedMesh;
                for (int part = 0; part < mesh.subMeshCount; part++)
                    Graphics.RenderMesh(look, mesh, part, shape.transform.localToWorldMatrix);
            }
        }

        void Collect(string[] tags)
        {
            _shapes.Clear();
            IReadOnlyList<ObjectTags> all = ObjectTags.Active;
            for (int i = 0; i < all.Count && _shapes.Count < MostShapes; i++)
            {
                if (!Finds(tags, all[i]))
                    continue;
                all[i].GetComponentsInChildren(_found);
                for (int j = 0; j < _found.Count && _shapes.Count < MostShapes; j++)
                {
                    if (_found[j].sharedMesh != null && !_found[j].TryGetComponent(out TMP_Text _) && !_shapes.Contains(_found[j]))
                        _shapes.Add(_found[j]);
                }
            }
        }

        internal static bool Finds(string[] tags, ObjectTags candidate)
        {
            if (candidate.Tags.Length == 0)
                return false;
            if (tags == null || tags.Length == 0)
                return true;
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == AnyTag || candidate.Has(tags[i]))
                    return true;
            }
            return false;
        }
    }
}
