using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Sensors
{
    // Button, switch or pressure plate. Anything that moves can press it: an object, a solid or ghost hand, the
    // player's body. The cap gives no resistance; whatever rests on it sinks to the base below.
    [CatalogBehaviour("pressable", typeof(PressableSettings), Description = "Notices when it is pushed down: a button or a pressure plate. A part named cap sinks in.")]
    public class Pressable : MonoBehaviour, ICatalogBehaviour, IPortProvider
    {
        public const string PlayerTag = "player";

        const string CapName = "cap";
        const float PressDepth = 0.7f;
        const float ReleaseDepth = 0.4f;
        const float LatchedDepth = 0.5f;
        const float GhostHandRadius = 0.04f;
        // A character controller stands this much above its skin width on whatever carries it.
        const float StandingGap = 0.005f;
        // Queries see a character controller at 80 % of its size: its feet end well above the ground there.
        const float Reach = 0.35f;
        const float CapReturnSpeed = 0.3f;

        static readonly Collider[] s_Hits = new Collider[24];

        readonly EventPort _pressed = new EventPort();
        readonly EventPort _released = new EventPort();
        readonly ValuePort _value = new ValuePort();

        PressableSettings _settings = new PressableSettings();
        Transform _transform;
        Transform _device;
        Transform _cap;
        Vector3 _capRest;
        float _capDepth;
        bool _down;

        public bool IsOn => _value.Value > 0f;

        public void Configure(object settings) => _settings = (PressableSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Output("pressed", _pressed, "is pressed", true);
            ports.Output("released", _released, "is let go");
            ports.Output("value", _value, "is pressed", true);
        }

        void Awake()
        {
            _transform = transform;
            var body = GetComponentInParent<Rigidbody>();
            _device = body != null ? body.transform : _transform;
            _cap = _transform.Find(CapName);
            if (_cap != null)
                _capRest = _cap.localPosition;
        }

        void FixedUpdate()
        {
            float travel = Mathf.Max(0.001f, _settings.size.y);
            float depth = MeasureDepth(travel, out GameObject source);

            if (!_down && depth >= travel * PressDepth)
            {
                _down = true;
                Change(_settings.mode == PressMode.Momentary || !IsOn, source);
            }
            else if (_down && depth <= travel * ReleaseDepth)
            {
                _down = false;
                if (_settings.mode == PressMode.Momentary)
                    Change(false, source);
            }
            MoveCap(depth, travel);
        }

        void Change(bool on, GameObject source)
        {
            _value.Set(on);
            (on ? _pressed : _released).Raise(new EventSignal(source, _transform.position));
        }

        // How far the deepest thing pushes the cap down, if everything on it is heavy enough.
        float MeasureDepth(float travel, out GameObject source)
        {
            source = null;
            float deepest = 0f;
            float mass = 0f;
            bool player = false;

            Vector3 half = new Vector3(_settings.size.x, travel, _settings.size.z) * 0.5f;
            Vector3 reach = half + Vector3.up * (Reach * 0.5f);
            int count = Physics.OverlapBoxNonAlloc(_transform.TransformPoint(0f, reach.y, 0f), reach, s_Hits,
                _transform.rotation, ~(1 << PlayerRig.RealThingsLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = s_Hits[i];
                Rigidbody body = hit.attachedRigidbody;
                bool isPlayer = hit is CharacterController || hit.gameObject.layer == PlayerRig.Layer;
                // Fixed scenery and the device the button sits on never press it.
                if (body == null && !isPlayer || hit.transform.IsChildOf(_device))
                    continue;

                float height = HeightOf(hit, half);
                if (hit is CharacterController standing)
                    height = Mathf.Max(0f, height - standing.skinWidth - StandingGap);
                if (height >= travel)
                    continue;

                GameObject owner = body != null ? body.gameObject : hit.gameObject;
                if (isPlayer)
                {
                    if (!TagFilter.Accepts(_settings.tags, PlayerTag))
                        continue;
                    player = true;
                }
                else
                {
                    owner.TryGetComponent(out ObjectTags tags);
                    if (!TagFilter.Matches(_settings.tags, tags))
                        continue;
                    mass += body.mass;
                }

                float depth = travel - height;
                if (depth > deepest)
                {
                    deepest = depth;
                    source = owner;
                }
            }

            if (_settings.ghostHands && TagFilter.Accepts(_settings.tags, PlayerTag))
            {
                for (int i = 0; i < PhysicsHand.All.Count; i++)
                {
                    PhysicsHand hand = PhysicsHand.All[i];
                    Vector3 local = _transform.InverseTransformPoint(hand.TargetPosition);
                    if (hand.IsSolid || Mathf.Abs(local.x) > half.x + GhostHandRadius
                        || Mathf.Abs(local.z) > half.z + GhostHandRadius || local.y < -GhostHandRadius)
                        continue;
                    float depth = travel - (local.y - GhostHandRadius);
                    if (depth <= 0f)
                        continue;
                    player = true;
                    if (depth > deepest)
                    {
                        deepest = depth;
                        source = hand.gameObject;
                    }
                }
            }

            return player || mass >= _settings.minKg ? Mathf.Min(deepest, travel) : 0f;
        }

        // Height of the collider's lowest part above the pressed position, measured under its centre.
        float HeightOf(Collider hit, Vector3 half)
        {
            Vector3 below = _transform.InverseTransformPoint(hit.bounds.center);
            below = new Vector3(Mathf.Clamp(below.x, -half.x, half.x), 0f, Mathf.Clamp(below.z, -half.z, half.z));
            Vector3 probe = _transform.TransformPoint(below);
            bool exact = hit is BoxCollider || hit is SphereCollider || hit is CapsuleCollider
                         || hit is MeshCollider mesh && mesh.convex;
            Vector3 closest = exact ? hit.ClosestPoint(probe) : hit.bounds.ClosestPoint(probe);
            return Mathf.Max(0f, _transform.InverseTransformPoint(closest).y);
        }

        void MoveCap(float depth, float travel)
        {
            if (_cap == null)
                return;
            // A switch that is on rests lower, so its state can be seen.
            float rest = _settings.mode == PressMode.Toggle && IsOn ? travel * LatchedDepth : 0f;
            float goal = Mathf.Max(depth, rest);
            goal = goal > _capDepth ? goal : Mathf.MoveTowards(_capDepth, goal, CapReturnSpeed * Time.fixedDeltaTime);
            if (goal == _capDepth)
                return;
            _capDepth = goal;
            _cap.localPosition = _capRest + Vector3.down * goal;
        }
    }
}
