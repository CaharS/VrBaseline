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
                if (IsScenery(node.Data))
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

        // Nothing in it ever moves or changes how it looks.
        internal static bool IsScenery(ObjectData data)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (entry.Value.enabled && BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition)
                    && !typeof(IStillBehaviour).IsAssignableFrom(definition.ComponentType))
                    return false;
            }
            foreach (ObjectData child in data.children.Values)
            {
                if (child.enabled && !IsScenery(child))
                    return false;
            }
            return true;
        }

        // Shapes with the same group are drawn as one. False for what has to be drawn by itself: see-through
        // surfaces are sorted by distance, and words are not shapes.
        internal static bool TryGroup(Renderer renderer, out (Material, float, int, int) group)
        {
            group = default;
            if (renderer.name != ObjectBuilder.ShapeName || renderer.sharedMaterial.renderQueue >= (int)RenderQueue.Transparent)
                return false;
            Bounds bounds = renderer.bounds;
            float cell = CellFor(bounds.size);
            Vector3 at = renderer.transform.position;
            group = (renderer.sharedMaterial, cell, Mathf.FloorToInt(at.x / cell), Mathf.FloorToInt(at.z / cell));
            return true;
        }

        static void Collect(ExperienceObject node, Dictionary<(Material, float, int, int), List<MeshRenderer>> groups)
        {
            Transform shape = node.transform.Find(ObjectBuilder.ShapeName);
            if (shape != null && shape.TryGetComponent(out MeshRenderer renderer) && TryGroup(renderer, out (Material, float, int, int) key))
            {
                if (!groups.TryGetValue(key, out List<MeshRenderer> group))
                    groups.Add(key, group = new List<MeshRenderer>());
                group.Add(renderer);
            }
            foreach (ExperienceObject part in node.Parts.Values)
                Collect(part, groups);
        }

        static float CellFor(Vector3 size)
        {
            float wanted = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * CellPerSize;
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
