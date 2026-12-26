using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VrBaseline.Player
{
    // Shows the player in the nearest mirror. The scene is not rendered twice: only the body, now with its head, the
    // controllers and everything held or worn are drawn again, the way they look in the mirror.
    [DefaultExecutionOrder(210)]
    public class PlayerReflection : MonoBehaviour
    {
        const float Furthest = 6f;
        const float LookAgainTime = 0.5f;

        static readonly List<IMirror> s_Mirrors = new List<IMirror>();
        static readonly int ToMirrorId = Shader.PropertyToID("_WorldToMirror");
        static readonly int ToWorldId = Shader.PropertyToID("_MirrorToWorld");
        static readonly int HalfSizeId = Shader.PropertyToID("_MirrorHalfSize");
        static readonly int ColorId = Shader.PropertyToID("_BaseColor");
        static readonly int PictureId = Shader.PropertyToID("_BaseMap");
        static readonly int PictureScaleId = Shader.PropertyToID("_BaseMap_ST");

        struct Item
        {
            public MeshRenderer Renderer;
            public Transform Transform;
            public Mesh Mesh;
        }

        [SerializeField] BodyView _view;
        [SerializeField] Transform _head;
        [Tooltip("Shown with everything that is attached to them or held by them.")]
        [SerializeField] Transform[] _worn;
        [SerializeField] Material _bodyMaterial;
        [SerializeField] Material _objectMaterial;

        readonly List<Item> _items = new List<Item>();
        readonly List<Transform> _roots = new List<Transform>();
        readonly List<MeshRenderer> _renderers = new List<MeshRenderer>();
        readonly List<Material> _materials = new List<Material>();
        readonly List<XRBaseInteractor> _holders = new List<XRBaseInteractor>();
        MaterialPropertyBlock _block;
        MaterialPropertyBlock _look;
        Transform _space;
        float _nextLook;

        public static void Register(IMirror mirror) => s_Mirrors.Add(mirror);

        public static void Unregister(IMirror mirror) => s_Mirrors.Remove(mirror);

        void Awake()
        {
            _block = new MaterialPropertyBlock();
            _look = new MaterialPropertyBlock();
            _space = _view.transform;
        }

        void LateUpdate()
        {
            IMirror mirror = _view.IsShown || _view.Vehicle != null ? Nearest() : null;
            if (mirror == null)
            {
                _nextLook = 0f;
                return;
            }
            // What is held changes, and so do the things inside of it.
            if (Time.unscaledTime >= _nextLook)
            {
                _nextLook = Time.unscaledTime + LookAgainTime;
                FindItems();
            }
            Draw(mirror);
        }

        IMirror Nearest()
        {
            IMirror nearest = null;
            float best = Furthest;
            Vector3 head = _head.position;
            for (int i = 0; i < s_Mirrors.Count; i++)
            {
                Pose surface = s_Mirrors[i].Surface;
                float distance = Vector3.Distance(head, surface.position);
                if (distance >= best || Vector3.Dot(head - surface.position, surface.forward) <= 0f)
                    continue;
                best = distance;
                nearest = s_Mirrors[i];
            }
            return nearest;
        }

        void FindItems()
        {
            _items.Clear();
            _roots.Clear();
            Transform vehicle = _view.Vehicle;
            if (vehicle != null)
                _roots.Add(vehicle);
            if (vehicle == null || _view.IsLeftBehind)
                _roots.AddRange(_worn);
            _roots.AddRange(_view.StillHeld);
            // Grows while it runs: a held tool can hold something itself.
            for (int r = 0; r < _roots.Count; r++)
            {
                _roots[r].GetComponentsInChildren(_renderers);
                for (int i = 0; i < _renderers.Count; i++)
                    AddItem(_renderers[i]);
                _roots[r].GetComponentsInChildren(_holders);
                for (int i = 0; i < _holders.Count; i++)
                {
                    List<IXRSelectInteractable> held = _holders[i].interactablesSelected;
                    for (int h = 0; h < held.Count; h++)
                    {
                        // Whatever the hand holds on to, such as a ladder, is not carried around.
                        if (held[h] is XRGrabInteractable grabbed && !_roots.Contains(grabbed.transform))
                            _roots.Add(grabbed.transform);
                    }
                }
            }
        }

        void AddItem(MeshRenderer renderer)
        {
            // Words, lines and glows are made of something else and stay out.
            if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null
                || renderer.sharedMaterial == null || !renderer.sharedMaterial.HasProperty(ColorId))
                return;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Renderer == renderer)
                    return;
            }
            _items.Add(new Item { Renderer = renderer, Transform = renderer.transform, Mesh = filter.sharedMesh });
        }

        void Draw(IMirror mirror)
        {
            Pose surface = mirror.Surface;
            Vector2 size = mirror.Size;
            Matrix4x4 toWorld = Matrix4x4.TRS(surface.position, surface.rotation, Vector3.one);
            _block.Clear();
            _block.SetMatrix(ToWorldId, toWorld);
            _block.SetMatrix(ToMirrorId, toWorld.inverse);
            _block.SetVector(HalfSizeId, size * 0.5f);

            // Drawn wherever the mirror is, not where the player is.
            var bounds = new Bounds(surface.position, Vector3.one * Mathf.Max(size.x, size.y));
            var look = new RenderParams(_objectMaterial)
            {
                layer = gameObject.layer,
                worldBounds = bounds,
                matProps = _block,
                shadowCastingMode = ShadowCastingMode.Off,
                lightProbeUsage = LightProbeUsage.Off,
            };
            for (int i = 0; i < _items.Count; i++)
            {
                Item item = _items[i];
                if (item.Renderer == null || !item.Renderer.enabled || !item.Renderer.gameObject.activeInHierarchy)
                    continue;
                Matrix4x4 place = item.Transform.localToWorldMatrix;
                item.Renderer.GetSharedMaterials(_materials);
                for (int part = 0; part < item.Mesh.subMeshCount && part < _materials.Count; part++)
                {
                    if (_materials[part] == null || !_materials[part].HasProperty(ColorId))
                        continue;
                    ReadLook(item.Renderer, _materials[part]);
                    Graphics.RenderMesh(look, item.Mesh, part, place);
                }
            }

            if (!_view.IsShown)
                return;
            _view.WriteWholeBody(_block);
            look.material = _bodyMaterial;
            Graphics.RenderMesh(look, _view.Mesh, 0, _space.localToWorldMatrix);
        }

        // Some objects change colour by themselves, such as a battery that runs empty.
        void ReadLook(MeshRenderer renderer, Material material)
        {
            Color color = material.GetColor(ColorId);
            if (renderer.HasPropertyBlock())
            {
                renderer.GetPropertyBlock(_look);
                if (_look.HasColor(ColorId))
                    color = _look.GetColor(ColorId);
            }
            Texture picture = material.HasProperty(PictureId) ? material.GetTexture(PictureId) : null;
            _block.SetColor(ColorId, color);
            _block.SetTexture(PictureId, picture != null ? picture : Texture2D.whiteTexture);
            Vector2 scale = picture != null ? material.GetTextureScale(PictureId) : Vector2.one;
            Vector2 offset = picture != null ? material.GetTextureOffset(PictureId) : Vector2.zero;
            _block.SetVector(PictureScaleId, new Vector4(scale.x, scale.y, offset.x, offset.y));
        }
    }
}
