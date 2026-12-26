using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Player
{
    // The things in the player's real room as solid shapes, all in one mesh. A child of the real room without an offset,
    // so they stay around the player wherever they go.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RealThingsView : MonoBehaviour
    {
        enum Look
        {
            Hidden,
            Frame,
            Solid,
        }

        // From the head and from the hands. What is near stays so a little longer.
        const float NearBody = 0.8f;
        const float NearHand = 0.4f;
        const float Longer = 0.2f;

        const int PoleSides = 16;
        internal const float Leg = 0.04f;
        internal const float TopThickness = 0.04f;
        internal const float ChairBack = 0.45f;
        const float Bar = 0.015f;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] RealFurniture _furniture;
        [SerializeField] FurnitureMeasuring _measuring;
        [SerializeField] RealTops _tops;
        [SerializeField] RealMatching _matching;
        [SerializeField] PlayerRig _rig;
        [SerializeField] Transform _head;
        [SerializeField] Transform[] _hands;
        [Tooltip("Shows what is behind them.")]
        [SerializeField] Material _faint;

        readonly List<Look> _looks = new List<Look>();
        readonly List<Vector3> _points = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<int> _triangles = new List<int>();
        MeshRenderer _renderer;
        Mesh _mesh;
        Material _solid;
        MaterialPropertyBlock _block;
        float _opacity = 1f;
        bool _isStale = true;

        void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _renderer.enabled = false;
            _solid = _renderer.sharedMaterial;
            _block = new MaterialPropertyBlock();
            _mesh = new Mesh { name = "Real Things", hideFlags = HideFlags.DontSave };
            GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        void OnEnable()
        {
            _furniture.Changed += OnChanged;
            _isStale = true;
        }

        void OnDisable()
        {
            _furniture.Changed -= OnChanged;
            _renderer.enabled = false;
        }

        void OnDestroy() => Destroy(_mesh);

        void OnChanged() => _isStale = true;

        void LateUpdate()
        {
            RealRoom room = _furniture.Room;
            List<RealThing> things = room.things;
            if (_looks.Count != things.Count)
            {
                _looks.Clear();
                for (int i = 0; i < things.Count; i++)
                    _looks.Add(Look.Hidden);
                _isStale = true;
            }
            RealThing only = _measuring.AsksAbout;
            RealThingsLook wanted = _rig.Settings.realThings;
            bool always = wanted == RealThingsLook.PlayersChoice ? !room.showsThingsOnlyNear : wanted == RealThingsLook.Always;
            // Whoever builds has to see what they build.
            bool all = _measuring.ShowsLines || always && !_rig.IsEditing;
            // Whoever measures them has to see them.
            bool chosen = only == null && !_measuring.ShowsLines;
            float opacity = chosen ? room.opacity : 1f;
            bool none = chosen && (wanted == RealThingsLook.Hidden || opacity <= 0f);
            if (opacity != _opacity && !none)
                Fade(opacity);
            for (int i = 0; i < things.Count; i++)
            {
                Look look = none ? Look.Hidden : LookOf(things[i], _looks[i], only, all);
                if (look == _looks[i])
                    continue;
                _looks[i] = look;
                _isStale = true;
            }
            if (_isStale)
                Build(things);
        }

        void Fade(float opacity)
        {
            _opacity = opacity;
            bool faint = opacity < 1f;
            _renderer.sharedMaterial = faint ? _faint : _solid;
            Color color = _faint.color;
            color.a = opacity;
            _block.SetColor(BaseColorId, color);
            _renderer.SetPropertyBlock(faint ? _block : null);
        }

        Look LookOf(RealThing thing, Look before, RealThing only, bool all)
        {
            if (only != null && thing != only)
                return Look.Hidden;
            // The experience shows the same in its place.
            if (only == null && thing == _matching.Matched && !_measuring.ShowsLines)
                return Look.Hidden;
            if (IsNear(thing, before == Look.Solid ? Longer : 0f) || _tops.IsUsed(thing))
                return Look.Solid;
            if (only == null && !all)
                return Look.Hidden;
            // A whole wall would hide everything the experience has behind it.
            return thing.kind == RealThingKind.Wall ? Look.Frame : Look.Solid;
        }

        bool IsNear(RealThing thing, float longer)
        {
            // At its own height: a step is never near the eyes of whoever is about to walk into it.
            Vector3 body = _furniture.ToRoom(_head.position);
            body.y = Mathf.Min(body.y, thing.position.y);
            if (thing.Distance(body) < NearBody + longer)
                return true;
            for (int i = 0; i < _hands.Length; i++)
            {
                if (thing.Distance(_furniture.ToRoom(_hands[i].position)) < NearHand + longer)
                    return true;
            }
            return false;
        }

        void Build(List<RealThing> things)
        {
            _isStale = false;
            _points.Clear();
            _normals.Clear();
            _triangles.Clear();
            for (int i = 0; i < things.Count; i++)
            {
                if (_looks[i] == Look.Solid)
                    Add(things[i]);
                else if (_looks[i] == Look.Frame)
                    AddFrame(things[i]);
            }
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetNormals(_normals);
            _mesh.SetTriangles(_triangles, 0);
            _renderer.enabled = _points.Count > 0;
        }

        void Add(RealThing thing)
        {
            var place = new Pose(thing.position, thing.Rotation);
            Vector3 half = thing.size * 0.5f;
            switch (thing.kind)
            {
                case RealThingKind.Pole:
                    AddPole(place, half.x, half.y);
                    break;
                case RealThingKind.Table:
                    AddTop(place, half);
                    break;
                case RealThingKind.Chair:
                    AddTop(place, half);
                    AddBox(place, new Vector3(-half.x, half.y, half.z - Leg), new Vector3(half.x, half.y + ChairBack, half.z));
                    break;
                default:
                    AddBox(place, -half, half);
                    break;
            }
        }

        // The edges of its front.
        void AddFrame(RealThing thing)
        {
            var place = new Pose(thing.position, thing.Rotation);
            Vector3 half = thing.size * 0.5f;
            float back = Bar - half.z;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (half.x - Bar * 0.5f);
                float y = side * (half.y - Bar * 0.5f);
                AddBox(place, new Vector3(x - Bar * 0.5f, -half.y, -half.z), new Vector3(x + Bar * 0.5f, half.y, back));
                AddBox(place, new Vector3(-half.x, y - Bar * 0.5f, -half.z), new Vector3(half.x, y + Bar * 0.5f, back));
            }
        }

        // On four legs.
        void AddTop(Pose place, Vector3 half)
        {
            float under = Mathf.Max(half.y - TopThickness, -half.y);
            AddBox(place, new Vector3(-half.x, under, -half.z), half);
            for (int i = 0; i < 4; i++)
            {
                float x = (i & 1) == 0 ? -half.x : half.x - Leg;
                float z = (i & 2) == 0 ? -half.z : half.z - Leg;
                AddBox(place, new Vector3(x, -half.y, z), new Vector3(x + Leg, under, z + Leg));
            }
        }

        void AddBox(Pose place, Vector3 min, Vector3 max)
        {
            Vector3 middle = (min + max) * 0.5f;
            Vector3 half = (max - min) * 0.5f;
            for (int axis = 0; axis < 3; axis++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 normal = Vector3.zero;
                    Vector3 across = Vector3.zero;
                    Vector3 along = Vector3.zero;
                    normal[axis] = side;
                    across[(axis + 1) % 3] = side;
                    along[(axis + 2) % 3] = 1f;
                    int first = _points.Count;
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 corner = normal + across * ((i & 1) == 0 ? -1f : 1f) + along * ((i & 2) == 0 ? -1f : 1f);
                        AddPoint(place, middle + Vector3.Scale(corner, half), normal);
                    }
                    AddTriangle(first, first + 1, first + 3);
                    AddTriangle(first, first + 3, first + 2);
                }
            }
        }

        void AddPole(Pose place, float radius, float half)
        {
            for (int i = 0; i < PoleSides; i++)
            {
                Vector3 from = Around(i);
                Vector3 to = Around(i + 1);
                Vector3 up = Vector3.up * half;
                int first = _points.Count;
                AddPoint(place, from * radius - up, from);
                AddPoint(place, to * radius - up, to);
                AddPoint(place, from * radius + up, from);
                AddPoint(place, to * radius + up, to);
                AddTriangle(first, first + 2, first + 3);
                AddTriangle(first, first + 3, first + 1);
                for (int end = -1; end <= 1; end += 2)
                {
                    first = _points.Count;
                    AddPoint(place, up * end, Vector3.up * end);
                    AddPoint(place, from * radius + up * end, Vector3.up * end);
                    AddPoint(place, to * radius + up * end, Vector3.up * end);
                    AddTriangle(first, end > 0 ? first + 2 : first + 1, end > 0 ? first + 1 : first + 2);
                }
            }
        }

        static Vector3 Around(int side)
        {
            float angle = side * 2f * Mathf.PI / PoleSides;
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
        }

        void AddPoint(Pose place, Vector3 point, Vector3 normal)
        {
            _points.Add(place.position + place.rotation * point);
            _normals.Add(place.rotation * normal);
        }

        void AddTriangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }
    }
}
