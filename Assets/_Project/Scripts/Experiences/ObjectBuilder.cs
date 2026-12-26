using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;
using VrBaseline.Experiences.Models;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // Turns resolved object data into GameObjects. The whole tree is built inactive, so behaviours are
    // configured and linked before any of them wakes up.
    public sealed class ObjectBuilder : IObjectSpawner
    {
        internal const string ShapeName = "Shape";
        internal const string MarkerName = "Marker";

        internal const float MarkerSize = 0.2f;

        static readonly Color s_MarkerColor = new Color(0.95f, 0.55f, 0.15f, 0.5f);

        // Instead of a model that is not there, or not yet.
        static readonly Color s_MissingColor = new Color(0.6f, 0.62f, 0.68f, 0.45f);

        static readonly Dictionary<ObjectShape, Mesh> s_Meshes = new Dictionary<ObjectShape, Mesh>();
        static readonly Dictionary<(float, float, bool), PhysicsMaterial> s_PhysicsMaterials = new Dictionary<(float, float, bool), PhysicsMaterial>();

        readonly TemplateResolver _resolver;
        readonly ObjectPalette _palette;
        readonly Transform _root;
        readonly bool _editing;
        // Rules of the objects built so far that nobody has taken yet.
        readonly List<(ExperienceObject Owner, string Key, RuleData Rule)> _rules = new List<(ExperienceObject, string, RuleData)>();
        readonly Dictionary<string, ObjectData> _spawnCache = new Dictionary<string, ObjectData>();
        // The object that is being built will fall as soon as it is played.
        bool _isLoose;

        // While editing, objects only have their looks and colliders: no physics, no behaviours and no links.
        public ObjectBuilder(TemplateResolver resolver, ObjectPalette palette, Transform root, bool editing = false)
        {
            _resolver = resolver;
            _palette = palette;
            _root = root;
            _editing = editing;
        }

        // Runs the rules that objects bring along. Without one they have none.
        internal RuleRunner Runner { get; set; }

        internal IRulePlayer RulePlayer { get; set; }

        // Without them, models are boxes.
        internal ModelStore Models { get; set; }

        // An object got its model later than the rest of it.
        internal event Action ModelArrived;

        // Returns an inactive object; activate it once everything linked to it exists.
        public ExperienceObject Build(string id, ObjectData data)
        {
            _isLoose = _editing && IsLoose(data);
            ExperienceObject built = BuildNode(id, data, _root, true);
            AssignInteractableColliders(built.gameObject);
            return built;
        }

        // Everything has to be reachable while editing: words get an area to point at, and things nobody sees
        // (wind, a light, a sensor) a marker as well. The object must be active.
        internal void MakeReachable(ExperienceObject built, float markerSize = MarkerSize)
        {
            if (built.GetComponentInChildren<Collider>() != null)
                return;
            // Words only get their shape when they are drawn, which is too late here.
            foreach (TMP_Text text in built.GetComponentsInChildren<TMP_Text>())
                text.ForceMeshUpdate();
            if (ObjectBounds.TryMeasure(built.transform, out Bounds bounds))
            {
                var area = built.gameObject.AddComponent<BoxCollider>();
                area.isTrigger = true;
                area.center = bounds.center;
                area.size = Vector3.Max(bounds.size, Vector3.one * 0.02f);
                return;
            }
            var marker = new GameObject(MarkerName);
            marker.transform.SetParent(built.transform, false);
            marker.transform.localScale = Vector3.one * markerSize;
            marker.AddComponent<MeshFilter>().sharedMesh = MeshFor(ObjectShape.Sphere);
            var renderer = marker.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = _palette.Get("", s_MarkerColor);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker.AddComponent<SphereCollider>().isTrigger = true;
        }

        public GameObject Spawn(string templateId, Vector3 position, Quaternion rotation)
        {
            if (!_spawnCache.TryGetValue(templateId, out ObjectData data))
            {
                try
                {
                    data = _resolver.ResolveTemplate(templateId);
                }
                catch (Exception exception) when (exception is KeyNotFoundException || exception is InvalidOperationException)
                {
                    Debug.LogWarning(exception.Message);
                }
                _spawnCache.Add(templateId, data);
            }
            if (data == null)
                return null;

            ExperienceObject built = Build(templateId, data);
            built.transform.SetPositionAndRotation(position, rotation);
            built.Home = new Pose(built.transform.localPosition, built.transform.localRotation);
            built.IsSpawned = true;
            built.gameObject.SetActive(true);
            StartRules(null);
            return built.gameObject;
        }

        // changed: objects that these rules move, hide or paint are added to it, when there is one.
        internal void StartRules(IDictionary<ExperienceObject, bool> changed)
        {
            foreach ((ExperienceObject owner, string key, RuleData rule) in _rules)
                AddRule(owner.Path + ":" + key, owner.gameObject, rule, owner.FindPart, changed);
            _rules.Clear();
        }

        internal void AddRule(string address, GameObject owner, RuleData rule, Func<string, ExperienceObject> find, IDictionary<ExperienceObject, bool> changed)
        {
            if (!rule.enabled || Runner == null)
                return;
            try
            {
                Runner.Add(new RuleBuilder(find, RulePlayer).Build(address, owner, rule));
                if (changed != null)
                    RuleBuilder.CollectChanged(rule, find, changed);
            }
            catch (InvalidOperationException exception)
            {
                Runner.Report(address, "Does nothing: " + exception.Message);
            }
        }

        ExperienceObject BuildNode(string id, ObjectData data, Transform parent, bool isRoot)
        {
            var target = new GameObject(id);
            if (isRoot)
                target.SetActive(false);
            target.transform.SetParent(parent, false);
            target.transform.SetLocalPositionAndRotation(data.position, Quaternion.Euler(data.rotation));

            var node = target.AddComponent<ExperienceObject>();
            node.Initialize(id, data);
            if (data.tags.Length > 0)
                target.AddComponent<ObjectTags>().SetTags(data.tags);
            AddShape(target.transform, data);

            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
                AddBehaviour(node, entry.Key, entry.Value);
            if (IsModel(data))
                ShowModel(target.transform.Find(ShapeName).gameObject, data, _isLoose || IsCarried(target));
            if (target.TryGetComponent(out Rigidbody body))
                SetWeight(body, data.physics);

            foreach (KeyValuePair<string, ObjectData> child in data.children)
            {
                if (child.Value.enabled)
                    node.AddPart(child.Key, BuildNode(child.Key, child.Value, target.transform, false));
            }
            if (!_editing)
            {
                Link(target, node, data.links);
                foreach (KeyValuePair<string, RuleData> rule in data.rules)
                    _rules.Add((node, rule.Key, rule.Value));
            }
            return node;
        }

        static void SetWeight(Rigidbody body, PhysicsData data)
        {
            body.mass = Mathf.Max(0.001f, data.mass);
            // A vehicle steers itself, and a mechanism is moved, not rolled.
            if (data.eco && !body.isKinematic && !body.TryGetComponent(out IDrivable _))
                body.gameObject.AddComponent<EcoMotion>();
        }

        // Falls and gets pushed around while playing. Vehicles and mechanisms move by rules of their own.
        internal static bool IsLoose(ObjectData data)
        {
            bool loose = false;
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (!entry.Value.enabled || !BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition))
                    continue;
                Type type = definition.ComponentType;
                if (typeof(IDrivable).IsAssignableFrom(type) || typeof(Mechanism).IsAssignableFrom(type))
                    return false;
                loose |= typeof(Grabbable).IsAssignableFrom(type) || typeof(PhysicalBody).IsAssignableFrom(type);
            }
            return loose;
        }

        // Gives an object that is being edited the weight it has while playing.
        internal static Rigidbody AddBody(ExperienceObject loose)
        {
            var body = loose.gameObject.AddComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            SetWeight(body, loose.Data.physics);
            return body;
        }

        void AddBehaviour(ExperienceObject node, string key, BehaviourData data)
        {
            if (!data.enabled)
                return;
            string type = data.TypeFor(key);
            bool known = BehaviourCatalog.TryGet(type, out BehaviourDefinition definition);
            if (_editing && !(known && typeof(IEditVisual).IsAssignableFrom(definition.ComponentType)))
                return;
            if (!known)
            {
                Debug.LogWarning($"'{node.Id}' uses the behaviour '{type}', which needs a newer version of the platform. It is kept in the file but does nothing.");
                return;
            }
            if (data.version > definition.Version)
                Debug.LogWarning($"'{node.Id}' uses '{type}' version {data.version}; this platform has version {definition.Version}.");

            Component component = definition.AddTo(node.gameObject, ExperienceJson.To(data.settings, definition.SettingsType));
            if (component is INeedsSpawner needsSpawner)
                needsSpawner.SetSpawner(this);
            if (component is INeedsMaterial needsMaterial)
                needsMaterial.SetMaterial(_palette.Effect);
            node.AddBehaviour(key, component);
        }

        // The shape is a child of its own, so its size does not stretch the object's parts.
        void AddShape(Transform parent, ObjectData data)
        {
            if (data.shape == ObjectShape.None)
                return;
            var shape = new GameObject(ShapeName);
            shape.transform.SetParent(parent, false);
            Mesh mesh = MeshFor(data.shape);
            shape.transform.localScale = ScaleFor(data.shape, data.size, mesh);
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = shape.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // The rest of a model follows when it is known how it moves.
            if (IsModel(data))
                return;
            renderer.sharedMaterial = _palette.Get(data.material, data.color);
            if (data.solid)
                AddCollider(shape, data.shape, mesh).sharedMaterial = PhysicsMaterialFor(data.physics);
            else if (_editing)
                AddTouchArea(shape, data.shape, mesh);
        }

        static bool IsModel(ObjectData data) => data.shape == ObjectShape.Model && data.model.Length > 0;

        // Whether it falls or gets held: Unity only lets shapes without hollows do that.
        static bool IsCarried(GameObject target) =>
            target.GetComponentInParent<Rigidbody>(true) != null || target.GetComponentInParent<XRBaseInteractable>(true) != null;

        void ShowModel(GameObject shape, ObjectData data, bool carried)
        {
            if (Models != null && Models.TryGet(data.model, out Model model))
            {
                DressAs(model, shape, data, carried);
                return;
            }
            shape.GetComponent<MeshRenderer>().sharedMaterial = _palette.Get("", s_MissingColor);
            BoxCollider place = null;
            if (data.solid || _editing)
            {
                place = shape.AddComponent<BoxCollider>();
                place.isTrigger = !data.solid;
                place.sharedMaterial = PhysicsMaterialFor(data.physics);
            }
            if (Models == null || Models.HasFailed(data.model))
                return;
            Models.Want(data.model, read =>
            {
                if (read == null || shape == null)
                    return;
                if (place != null)
                {
                    place.enabled = false;
                    UnityEngine.Object.Destroy(place);
                }
                DressAs(read, shape, data, carried);
                ModelArrived?.Invoke();
            });
        }

        void DressAs(Model model, GameObject shape, ObjectData data, bool carried)
        {
            shape.transform.localScale = ScaleFor(data.shape, data.size, model.Mesh);
            shape.GetComponent<MeshFilter>().sharedMesh = model.Mesh;
            Material[] materials = model.MaterialsFor(data.color, _palette);
            if (data.material.Length > 0)
            {
                materials = new Material[materials.Length];
                Array.Fill(materials, _palette.Get(data.material, data.color));
            }
            shape.GetComponent<MeshRenderer>().sharedMaterials = materials;
            if (!data.solid && !_editing)
                return;

            Collider collider;
            bool closed = carried || !data.solid;
            if (closed && model.Hull == null)
            {
                var box = shape.AddComponent<BoxCollider>();
                box.center = Vector3.zero;
                box.size = Vector3.Max(model.Size, Vector3.one * (ModelInfo.LongestOf(model.Size) * 0.01f));
                collider = box;
            }
            else
            {
                // Inside of a house that stands, but not inside of a cup that is held.
                var exact = shape.AddComponent<MeshCollider>();
                exact.convex = closed;
                exact.sharedMesh = closed ? model.Hull : model.Mesh;
                collider = exact;
            }
            collider.isTrigger = !data.solid;
            collider.sharedMaterial = PhysicsMaterialFor(data.physics);
        }

        // Lets things without a collider be pointed at while editing, without getting in the way.
        static void AddTouchArea(GameObject shape, ObjectShape kind, Mesh mesh)
        {
            // Triggers must be convex, which a flat mesh is not.
            Collider area = kind == ObjectShape.Plane ? shape.AddComponent<BoxCollider>() : AddCollider(shape, kind, mesh);
            area.isTrigger = true;
        }

        static Collider AddCollider(GameObject shape, ObjectShape kind, Mesh mesh)
        {
            switch (kind)
            {
                case ObjectShape.Cube:
                case ObjectShape.Model:
                    return shape.AddComponent<BoxCollider>();
                case ObjectShape.Sphere:
                    return shape.AddComponent<SphereCollider>();
                case ObjectShape.Capsule:
                    var capsule = shape.AddComponent<CapsuleCollider>();
                    capsule.height = 2f;
                    return capsule;
                default:
                    // A capsule would turn flat cylinders (plates, wheels) into balls.
                    var exact = shape.AddComponent<MeshCollider>();
                    exact.sharedMesh = mesh;
                    exact.convex = kind == ObjectShape.Cylinder;
                    return exact;
            }
        }

        // Unity's cylinder and capsule are 2 m tall and its plane 10 m wide; sizes in data are metres.
        // mesh: what the shape is drawn with. Models have a size of their own.
        internal static Vector3 ScaleFor(ObjectShape shape, Vector3 size, Mesh mesh)
        {
            switch (shape)
            {
                case ObjectShape.Cylinder:
                case ObjectShape.Capsule:
                    return new Vector3(size.x, size.y * 0.5f, size.z);
                case ObjectShape.Plane:
                    return new Vector3(size.x * 0.1f, 1f, size.z * 0.1f);
                case ObjectShape.Model:
                    Vector3 own = mesh.bounds.size;
                    return new Vector3(own.x > 0f ? size.x / own.x : 1f, own.y > 0f ? size.y / own.y : 1f, own.z > 0f ? size.z / own.z : 1f);
                default:
                    return size;
            }
        }

        static Mesh MeshFor(ObjectShape shape)
        {
            if (s_Meshes.TryGetValue(shape, out Mesh mesh) && mesh != null)
                return mesh;
            string file = shape == ObjectShape.Cube || shape == ObjectShape.Model ? "Cube.fbx" : "New-" + shape + ".fbx";
            mesh = Resources.GetBuiltinResource<Mesh>(file);
            s_Meshes[shape] = mesh;
            return mesh;
        }

        static PhysicsMaterial PhysicsMaterialFor(PhysicsData data)
        {
            var key = (data.bounciness, data.friction, data.absorbs);
            if (s_PhysicsMaterials.TryGetValue(key, out PhysicsMaterial material) && material != null)
                return material;
            material = new PhysicsMaterial($"Bounce {data.bounciness:0.##} Friction {data.friction:0.##}")
            {
                bounciness = Mathf.Clamp01(data.bounciness),
                dynamicFriction = Mathf.Max(0f, data.friction),
                staticFriction = Mathf.Max(0f, data.friction),
                bounceCombine = data.absorbs ? PhysicsMaterialCombine.Minimum : PhysicsMaterialCombine.Average,
                frictionCombine = data.absorbs ? PhysicsMaterialCombine.Maximum : PhysicsMaterialCombine.Average,
                hideFlags = HideFlags.DontSave,
            };
            s_PhysicsMaterials[key] = material;
            return material;
        }

        // A lever on a tool is its own handle: each collider belongs to the nearest interactable above it.
        static void AssignInteractableColliders(GameObject root)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger)
                    continue;
                var owner = collider.GetComponentInParent<XRBaseInteractable>(true);
                if (owner != null)
                    owner.colliders.Add(collider);
            }
        }

        public static void Link(GameObject owner, ExperienceObject node, IReadOnlyDictionary<string, LinkData> links) =>
            Link(owner, node.FindPart, links);

        internal static void Link(GameObject owner, Func<string, ExperienceObject> find, IReadOnlyDictionary<string, LinkData> links)
        {
            ObjectLinks holder = null;
            foreach (KeyValuePair<string, LinkData> entry in links)
            {
                LinkData link = entry.Value;
                if (!link.enabled)
                    continue;

                string error = null;
                if (!TryFindEnd(find, link.from, out Component from, out string output, ref error)
                    | !TryFindEnd(find, link.to, out Component to, out string input, ref error))
                {
                    Debug.LogWarning($"Link '{entry.Key}' on '{owner.name}' is skipped: {error}.");
                    continue;
                }
                LinkConnection connection = LinkConnection.Create(from, output, to, input, link.scale, link.offset, out error);
                if (connection == null)
                {
                    Debug.LogWarning($"Link '{entry.Key}' on '{owner.name}' is skipped: {error}.");
                    continue;
                }
                if (holder == null && !owner.TryGetComponent(out holder))
                    holder = owner.AddComponent<ObjectLinks>();
                holder.Add(connection);
            }
        }

        static bool TryFindEnd(Func<string, ExperienceObject> find, string end, out Component behaviour, out string port, ref string error)
        {
            behaviour = null;
            port = null;
            int colon = end.IndexOf(':');
            int dot = end.LastIndexOf('.');
            if (colon < 0 || dot < colon)
            {
                error ??= $"'{end}' is not written as part:behaviour.port";
                return false;
            }
            string key = end.Substring(colon + 1, dot - colon - 1);
            port = end.Substring(dot + 1);
            ExperienceObject part = find(end.Substring(0, colon));
            if (part == null || !part.Behaviours.TryGetValue(key, out behaviour))
            {
                error ??= $"there is no '{end}'";
                return false;
            }
            return true;
        }
    }
}
