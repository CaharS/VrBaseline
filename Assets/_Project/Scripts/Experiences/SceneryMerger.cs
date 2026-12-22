using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // Draws the objects that can never move as a few large meshes instead of one by one. The objects and their
    // colliders stay as they are, only their own renderers are switched off.
    sealed class SceneryMerger
    {
        // Merged pieces stay small enough to be left out when they are behind the player. Things bigger than a
        // cell, such as distant buildings, share cells of their own size.
        const float SmallestCell = 8f;
        const float CellPerSize = 4f;

        readonly List<Mesh> _meshes = new List<Mesh>();

        public void Merge(IEnumerable<ExperienceObject> objects, Transform parent)
        {
            var groups = new Dictionary<(Material, float, int, int), List<MeshRenderer>>();
            foreach (ExperienceObject node in objects)
            {
                if (IsScenery(node))
                    Collect(node, groups);
            }
            foreach (KeyValuePair<(Material, float, int, int), List<MeshRenderer>> group in groups)
            {
                if (group.Value.Count > 1)
                    MergeGroup(group.Key.Item1, group.Value, parent);
            }
        }

        public void Release()
        {
            foreach (Mesh mesh in _meshes)
                Object.Destroy(mesh);
            _meshes.Clear();
        }

        static bool IsScenery(ExperienceObject node)
        {
            foreach (Component behaviour in node.Behaviours.Values)
            {
                if (!(behaviour is IStillBehaviour))
                    return false;
            }
            foreach (ExperienceObject part in node.Parts.Values)
            {
                if (!IsScenery(part))
                    return false;
            }
            return true;
        }

        static void Collect(ExperienceObject node, Dictionary<(Material, float, int, int), List<MeshRenderer>> groups)
        {
            Transform shape = node.transform.Find(ObjectBuilder.ShapeName);
            // See-through surfaces are sorted by distance, which only works one by one.
            if (shape != null && shape.TryGetComponent(out MeshRenderer renderer) && renderer.sharedMaterial.renderQueue < (int)RenderQueue.Transparent)
            {
                Vector3 at = shape.position;
                float cell = CellFor(renderer.bounds.size);
                var key = (renderer.sharedMaterial, cell, Mathf.FloorToInt(at.x / cell), Mathf.FloorToInt(at.z / cell));
                if (!groups.TryGetValue(key, out List<MeshRenderer> group))
                    groups.Add(key, group = new List<MeshRenderer>());
                group.Add(renderer);
            }
            foreach (ExperienceObject part in node.Parts.Values)
                Collect(part, groups);
        }

        static float CellFor(Vector3 size)
        {
            float wanted = Mathf.Max(size.x, size.y, size.z) * CellPerSize;
            float cell = SmallestCell;
            while (cell < wanted)
                cell *= 4f;
            return cell;
        }

        void MergeGroup(Material material, List<MeshRenderer> renderers, Transform parent)
        {
            var pieces = new CombineInstance[renderers.Count];
            int vertices = 0;
            for (int i = 0; i < pieces.Length; i++)
            {
                Mesh shape = renderers[i].GetComponent<MeshFilter>().sharedMesh;
                pieces[i] = new CombineInstance { mesh = shape, transform = parent.worldToLocalMatrix * renderers[i].localToWorldMatrix };
                vertices += shape.vertexCount;
                renderers[i].enabled = false;
            }
            var mesh = new Mesh { name = "Scenery", hideFlags = HideFlags.DontSave, indexFormat = vertices > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.CombineMeshes(pieces);
            mesh.UploadMeshData(true);
            _meshes.Add(mesh);

            var target = new GameObject("Scenery");
            target.transform.SetParent(parent, false);
            target.AddComponent<MeshFilter>().sharedMesh = mesh;
            var merged = target.AddComponent<MeshRenderer>();
            merged.sharedMaterial = material;
            merged.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
