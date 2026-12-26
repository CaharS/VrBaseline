using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // Draws the objects that can never move as a few large meshes instead of one by one, and what moves with all its
    // parts as one mesh for each of its colours. The objects and their colliders stay as they are, only their own
    // renderers are switched off.
    sealed class SceneryMerger
    {
        // Merged pieces stay small enough to be left out when they are behind the player. Things bigger than a
        // cell, such as distant buildings, share cells of their own size.
        const float SmallestCell = 8f;
        const float CellPerSize = 4f;
        // Merging copies the shape for every object. Large models are better drawn by themselves.
        const int MostVertices = 3000;

        readonly List<Mesh> _meshes = new List<Mesh>();
        IReadOnlyDictionary<ExperienceObject, bool> _changed;

        // changed: what rules move, hide or paint. True when that only ever happens to the whole of it.
        public void Merge(IEnumerable<ExperienceObject> objects, Transform parent, IReadOnlyDictionary<ExperienceObject, bool> changed = null)
        {
            _changed = changed;
            var groups = new Dictionary<(Material, float, int, int), List<MeshRenderer>>();
            var moving = new Dictionary<(Material, Transform), List<MeshRenderer>>();
            foreach (ExperienceObject node in objects)
            {
                if (IsScenery(node.Data) && !IsChanged(node))
                    Collect(node, groups);
                else
                    CollectMoving(node, null, moving);
            }
            foreach (KeyValuePair<(Material, float, int, int), List<MeshRenderer>> group in groups)
            {
                if (group.Value.Count > 1)
                    MergeGroup(group.Key.Item1, group.Value, parent);
            }
            foreach (KeyValuePair<(Material, Transform), List<MeshRenderer>> group in moving)
            {
                if (group.Value.Count > 1)
                    MergeGroup(group.Key.Item1, group.Value, group.Key.Item2);
            }
        }

        bool IsChanged(ExperienceObject node)
        {
            if (_changed == null || _changed.Count == 0)
                return false;
            if (_changed.ContainsKey(node))
                return true;
            foreach (ExperienceObject part in node.Parts.Values)
            {
                if (IsChanged(part))
                    return true;
            }
            return false;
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
            if (Has(data, out _))
                return false;
            foreach (ObjectData child in data.children.Values)
            {
                if (child.enabled && !IsScenery(child))
                    return false;
            }
            return true;
        }

        // Whether anything on it can move it or change its looks. Whole: only together with all its parts.
        static bool Has(ObjectData data, out bool whole)
        {
            bool any = false;
            whole = true;
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (!entry.Value.enabled || !BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition)
                    || typeof(IStillBehaviour).IsAssignableFrom(definition.ComponentType))
                    continue;
                any = true;
                whole &= typeof(IWholeBehaviour).IsAssignableFrom(definition.ComponentType);
            }
            return any;
        }

        // Shapes with the same group are drawn as one. False for what has to be drawn by itself: see-through
        // surfaces are sorted by distance, and words are not shapes.
        internal static bool TryGroup(Renderer renderer, out (Material, float, int, int) group)
        {
            group = default;
            if (!CanMerge(renderer))
                return false;
            Bounds bounds = renderer.bounds;
            float cell = CellFor(bounds.size);
            Vector3 at = renderer.transform.position;
            group = (renderer.sharedMaterial, cell, Mathf.FloorToInt(at.x / cell), Mathf.FloorToInt(at.z / cell));
            return true;
        }

        static bool CanMerge(Renderer renderer) =>
            renderer.name == ObjectBuilder.ShapeName && renderer.sharedMaterial.renderQueue < (int)RenderQueue.Transparent
            && renderer.TryGetComponent(out MeshFilter filter) && filter.sharedMesh.subMeshCount == 1 && filter.sharedMesh.vertexCount <= MostVertices;

        // Carrier: what all of this moves with. Null when its parts may move or change by themselves.
        void CollectMoving(ExperienceObject node, Transform carrier, Dictionary<(Material, Transform), List<MeshRenderer>> groups)
        {
            bool byRule = false;
            bool wholeByRule = true;
            if (_changed != null)
                byRule = _changed.TryGetValue(node, out wholeByRule);
            if (Has(node.Data, out bool whole) || byRule)
                carrier = whole && (!byRule || wholeByRule) ? node.transform : null;
            Transform shape = carrier != null ? node.transform.Find(ObjectBuilder.ShapeName) : null;
            if (shape != null && shape.TryGetComponent(out MeshRenderer renderer) && CanMerge(renderer))
                AddTo(groups, (renderer.sharedMaterial, carrier), renderer);
            foreach (ExperienceObject part in node.Parts.Values)
                CollectMoving(part, carrier, groups);
        }

        static void AddTo<T>(Dictionary<T, List<MeshRenderer>> groups, T key, MeshRenderer renderer)
        {
            if (!groups.TryGetValue(key, out List<MeshRenderer> group))
                groups.Add(key, group = new List<MeshRenderer>());
            group.Add(renderer);
        }

        static void Collect(ExperienceObject node, Dictionary<(Material, float, int, int), List<MeshRenderer>> groups)
        {
            Transform shape = node.transform.Find(ObjectBuilder.ShapeName);
            if (shape != null && shape.TryGetComponent(out MeshRenderer renderer) && TryGroup(renderer, out (Material, float, int, int) key))
                AddTo(groups, key, renderer);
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
