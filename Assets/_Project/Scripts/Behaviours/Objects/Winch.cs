using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // A rope with a hook at its end. The empty hook is only a point swinging on the rope; a load is a simulated body
    // hanging from a joint, so it knocks things over and comes to rest on them. The rope never pulls harder than it
    // can: it runs out when the load is stuck, and stops running out when the load stands.
    [CatalogBehaviour("winch", typeof(WinchSettings), Description = "Hangs a hook on a rope and lifts heavy things with it. A part named hook hangs at its end.")]
    public class Winch : MonoBehaviour, ICatalogBehaviour, INeedsMaterial, IPortProvider
    {
        const string HookName = "hook";
        const float SearchInterval = 0.1f;
        // Rope that may lie slack once the hook or the load stands on something.
        const float Slack = 0.25f;
        // Rope runs out when the load is held back by more than this and what is wound up in one step, so a load that
        // comes free does not leap. Lets go of a load that was put elsewhere.
        const float Strain = 0.01f;
        const float Torn = 2f;
        // How long a load stays slippery after it was held back.
        const float SlipTime = 0.3f;
        // An empty hook slides along what it touches, this many times a step.
        const int Slides = 3;
        const float Skin = 0.005f;
        const float HookRadius = 0.12f;
        // Shares of the speed taken each second at a swing of 0.
        const float SwingDamping = 1.6f;
        const float FreeDamping = 0.05f;
        const float SpinDamping = 1.2f;
        const float AnchorSmoothing = 0.1f;
        // Ropes from the hook to the corners of a load reach out at most this many times as far as they go down.
        const float WidestSling = 1.4f;

        const float RopeWidth = 0.05f;
        const float SlingWidth = 0.03f;
        const float RingWidth = 0.09f;
        const float RingRadius = 0.5f;
        const float RingGap = 0.03f;
        const float RingDistance = 100f;
        const int RingPoints = 32;

        static readonly int s_TintId = Shader.PropertyToID("_Color");
        static readonly Color s_Rope = new Color(0.13f, 0.14f, 0.16f);
        static readonly Color s_Ring = new Color(1f, 0.85f, 0.2f);
        static readonly Color s_RingReady = new Color(0.25f, 0.85f, 0.35f);

        static readonly List<Winch> s_Carrying = new List<Winch>();
        static PhysicsMaterial s_Slippery;
        static readonly Collider[] s_Near = new Collider[32];
        static readonly RaycastHit[] s_Hits = new RaycastHit[16];

        readonly EventPort _picked = new EventPort();
        readonly EventPort _dropped = new EventPort();
        readonly ValuePort _carrying = new ValuePort();
        readonly ValuePort _ready = new ValuePort();
        readonly ValuePort _weight = new ValuePort();
        readonly ValuePort _moving = new ValuePort();

        WinchSettings _settings = new WinchSettings();
        Material _material;
        Transform _transform;
        Transform _hook;
        // How far the hook itself hangs down from the end of the rope.
        float _hookDrop;
        Rigidbody _anchor;
        ConfigurableJoint _joint;
        LineRenderer _rope;
        LineRenderer _ring;
        readonly LineRenderer[] _slings = new LineRenderer[2];
        readonly Vector3[] _corners = new Vector3[4];

        float _hoist;
        bool _powered = true;
        float _length;
        float _speed;
        Vector3 _anchorPosition;
        Vector3 _anchorVelocity;
        // How fast the rope got longer in the last step.
        float _paidOut;
        // The load goes down along with it.
        bool _paysOut;
        // The end of the rope, before and after the last physics step.
        Vector3 _before;
        Vector3 _end;
        Vector3 _endVelocity;

        Rigidbody _load;
        readonly List<Collider> _loadColliders = new List<Collider>();
        readonly List<PhysicsMaterial> _loadMaterials = new List<PhysicsMaterial>();
        bool _slips;
        float _slipsUntil;
        Bounds _loadBox;
        // Where the load hangs, in its own space.
        Vector3 _hold;
        Rigidbody _near;
        Bounds _nearBox;
        float _nextSearch;

        public bool Carries => _load != null;

        // A load on a hook is in somebody's hands.
        public static bool IsCarried(Rigidbody body)
        {
            for (int i = 0; i < s_Carrying.Count; i++)
            {
                if (s_Carrying[i]._load == body)
                    return true;
            }
            return false;
        }

        public void SetMaterial(Material material) => _material = material;

        public void Configure(object settings)
        {
            _settings = (WinchSettings)settings;
            _settings.longest = Mathf.Max(_settings.shortest, _settings.longest);
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("hoist", value => _hoist = Mathf.Clamp(value, -1f, 1f), wire: "winds, -1 down to 1 up");
            ports.Input("power", value => _powered = value > 0.5f, "has power", true);
            ports.Input("hook", (EventSignal signal) => UseHook());
            ports.Input("pick", (EventSignal signal) => Pick(), "picks up");
            ports.Input("letGo", (EventSignal signal) => LetGo(), "lets go");
            ports.Output("picked", _picked, "picks something up", true);
            ports.Output("dropped", _dropped, "lets something go", true);
            ports.Output("carrying", _carrying, "carries something", true);
            ports.Output("ready", _ready, isSwitch: true, wire: "can pick something up");
            ports.Output("weight", _weight, "the weight on it");
            ports.Output("moving", _moving, wire: "how fast the rope moves, 0 to 1");
        }

        void Awake()
        {
            _transform = transform;
            _hook = _transform.Find(HookName);
            _length = _settings.shortest;
            if (_hook != null)
            {
                _length = Mathf.Clamp(_hook.localPosition.magnitude, _settings.shortest, _settings.longest);
                foreach (Renderer shape in _hook.GetComponentsInChildren<Renderer>(true))
                    _hookDrop = Mathf.Max(_hookDrop, _hook.position.y - shape.bounds.min.y);
            }
            _rope = CreateLine("Rope", 2, RopeWidth, s_Rope);
            for (int i = 0; i < _slings.Length; i++)
                _slings[i] = CreateLine("Sling " + (i + 1), 3, SlingWidth, s_Rope);
            _ring = CreateRing();
        }

        void OnEnable()
        {
            _anchorPosition = _transform.position;
            _anchorVelocity = Vector3.zero;
            _end = _before = _anchorPosition + Vector3.down * _length;
            _endVelocity = Vector3.zero;
            _speed = 0f;
        }

        void OnDisable() => LetGo();

        void OnDestroy()
        {
            if (_anchor != null)
                Destroy(_anchor.gameObject);
        }

        public void UseHook()
        {
            if (_load != null)
                LetGo();
            else
                Pick();
        }

        public void Pick()
        {
            if (_load != null || !isActiveAndEnabled)
                return;
            Search();
            if (_near == null)
                return;

            _load = _near;
            _loadBox = _nearBox;
            _hold = HoldPoint(_load, _loadBox);
            Vector3 hold = _load.transform.TransformPoint(_hold);
            _length = Mathf.Clamp(Vector3.Distance(_transform.position, hold) - _settings.sling, _settings.shortest, _settings.longest);
            _speed = 0f;
            _paysOut = false;
            _load.GetComponentsInChildren(_loadColliders);
            _loadMaterials.Clear();
            for (int i = 0; i < _loadColliders.Count; i++)
                _loadMaterials.Add(_loadColliders[i].sharedMaterial);
            HangUp();
            s_Carrying.Add(this);
            _carrying.Set(1f);
            _weight.Set(_load.mass);
            SetReady(null);
            _picked.Raise(new EventSignal(_load.gameObject, hold));
        }

        public void LetGo()
        {
            if (!s_Carrying.Remove(this))
                return;
            SetSlippery(false);
            Rigidbody load = _load;
            _load = null;
            if (_joint != null)
            {
                // It is gone only at the end of the frame, and there may be a physics step before that.
                _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Free;
                Destroy(_joint);
            }
            _joint = null;
            _carrying.Set(0f);
            _weight.Set(0f);
            _before = _end;
            if (load == null)
                return;
            _endVelocity = load.isKinematic ? Vector3.zero : load.linearVelocity;
            _dropped.Raise(new EventSignal(load.gameObject, load.position));
        }

        // The load hangs from a body that goes where the winch goes, so the winch itself needs none.
        void HangUp()
        {
            if (_anchor == null)
            {
                _anchor = new GameObject(name + " Anchor").AddComponent<Rigidbody>();
                _anchor.isKinematic = true;
            }
            _anchor.position = _anchor.transform.position = _transform.position;
            _joint = _anchor.gameObject.AddComponent<ConfigurableJoint>();
            _joint.autoConfigureConnectedAnchor = false;
            _joint.xMotion = _joint.yMotion = _joint.zMotion = ConfigurableJointMotion.Limited;
            _joint.anchor = Vector3.zero;
            _joint.linearLimit = RopeLimit;
            _joint.connectedBody = _load;
            _joint.connectedAnchor = _hold;
            _load.WakeUp();
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 anchor = _transform.position;
            _anchorVelocity = Vector3.Lerp(_anchorVelocity, (anchor - _anchorPosition) / dt, 1f - Mathf.Exp(-dt / AnchorSmoothing));
            bool moved = anchor != _anchorPosition;
            _anchorPosition = anchor;

            float wanted = _powered ? _hoist * _settings.speed : 0f;
            _speed = _settings.easeTime > 0f
                ? Mathf.MoveTowards(_speed, wanted, _settings.speed / _settings.easeTime * dt)
                : wanted;
            float length = Mathf.Clamp(_length - _speed * dt, _settings.shortest, _settings.longest);
            // Wound up or run out completely.
            if (length == _length)
                _speed = 0f;
            _moving.Set(_settings.speed > 0f ? Mathf.Abs(_speed) / _settings.speed : 0f);

            _before = _end;
            if (_load != null)
                Carry(anchor, length, moved, dt);
            else
                SwingHook(anchor, length, dt);

            if (_load == null && Time.time >= _nextSearch)
                Search();
        }

        void Carry(Vector3 anchor, float length, bool moved, float dt)
        {
            if (!IsLiftable(_load))
            {
                LetGo();
                return;
            }
            Vector3 hold = _load.position + _load.rotation * _hold;
            float distance = Vector3.Distance(anchor, hold) - _settings.sling;
            if (distance - _length > Torn)
            {
                LetGo();
                return;
            }
            length = RopeFor(length, distance, Mathf.Max(0f, _length - length) + Strain, _settings.shortest, _settings.longest);
            bool tight = distance > _length - Strain;
            // Pressed against something from below, friction would keep it there for good.
            if (distance > _length + Strain)
                _slipsUntil = Time.time + SlipTime;
            SetSlippery(Time.time < _slipsUntil);
            float late = _length - distance;
            bool paidOut = _paysOut;
            _paidOut = (length - _length) / dt;
            _paysOut = tight && _paidOut > 0f;
            if (moved || length != _length || _paysOut != paidOut)
            {
                _length = length;
                _anchor.MovePosition(anchor);
                _joint.linearLimit = RopeLimit;
                _load.WakeUp();
                if (_paysOut)
                    GoDownWithRope((anchor - hold).normalized, late, dt);
            }
            _end = Vector3.MoveTowards(hold, anchor, _settings.sling);
            if (_load.IsSleeping() || distance < _length - 0.02f)
                return;
            Vector3 swing = _load.linearVelocity - _anchorVelocity;
            swing.y = 0f;
            _load.AddForce(swing * -Damping, ForceMode.Acceleration);
            _load.AddTorque(_load.angularVelocity * -SpinDamping, ForceMode.Acceleration);
        }

        // At the end of the rope the joint would stop the load dead, again and again while there is more and more rope.
        void GoDownWithRope(Vector3 up, float late, float dt)
        {
            float rising = Vector3.Dot(_load.linearVelocity - _anchorVelocity, up);
            float wanted = -_paidOut - late / dt * 0.5f;
            _load.AddForce(up * (wanted - rising), ForceMode.VelocityChange);
            if (_load.useGravity)
                _load.AddForce(up * -Vector3.Dot(Physics.gravity, up), ForceMode.Acceleration);
        }

        void SetSlippery(bool slips)
        {
            if (slips == _slips)
                return;
            _slips = slips;
            if (slips && s_Slippery == null)
                s_Slippery = new PhysicsMaterial("Caught load") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < _loadColliders.Count; i++)
            {
                if (_loadColliders[i] != null)
                    _loadColliders[i].sharedMaterial = slips ? s_Slippery : _loadMaterials[i];
            }
        }

        SoftJointLimit RopeLimit => new SoftJointLimit { limit = _length + _settings.sling + (_paysOut ? Strain : 0f) };

        float Damping => Mathf.Lerp(SwingDamping, FreeDamping, _settings.swing);

        // Slack is wound up at once; a load that is held back pulls the rope out.
        internal static float RopeFor(float length, float distance, float strain, float shortest, float longest) =>
            Mathf.Clamp(Mathf.Clamp(length, distance - strain, distance + Slack), shortest, longest);

        void SwingHook(Vector3 anchor, float length, float dt)
        {
            float before = _length;
            _length = Mathf.Clamp(Mathf.Min(length, Vector3.Distance(anchor, _end) + Slack), _settings.shortest, _settings.longest);
            _paidOut = Mathf.Max(0f, _length - before) / dt;
            Vector3 next = _end;
            Swing(anchor, _anchorVelocity, _length, _paidOut, Damping, dt, ref next, ref _endVelocity);
            _end = SlideTo(next);
            // Caught on something, the hook holds the rope. Pulled out completely, it comes free.
            float distance = Vector3.Distance(anchor, _end);
            if (distance > _settings.longest + Strain)
                _end = next;
            else
                _length = Mathf.Max(_length, distance);
        }

        // Swept with the lowest bit of the hook, so it comes to rest on whatever is below.
        Vector3 SlideTo(Vector3 goal)
        {
            Vector3 drop = Vector3.down * Mathf.Max(0f, _hookDrop - HookRadius);
            Vector3 at = _end;
            for (int i = 0; i < Slides; i++)
            {
                Vector3 way = goal - at;
                float distance = way.magnitude;
                if (distance < 1e-5f)
                    break;
                way /= distance;
                if (!Physics.SphereCast(at + drop, HookRadius, way, out RaycastHit hit, distance + Skin, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore))
                    return goal;
                float free = Mathf.Clamp(hit.distance - Skin, 0f, distance);
                at += way * free;
                goal = at + Vector3.ProjectOnPlane(way * (distance - free), hit.normal);
                if (Vector3.Dot(_endVelocity, hit.normal) < 0f)
                    _endVelocity = Vector3.ProjectOnPlane(_endVelocity, hit.normal) * 0.9f;
            }
            return at;
        }

        // A point on a rope: free to fall until the rope is tight.
        internal static void Swing(Vector3 anchor, Vector3 anchorVelocity, float length, float paidOut, float damping, float dt, ref Vector3 position, ref Vector3 velocity)
        {
            velocity += Physics.gravity * dt;
            Vector3 swing = velocity - anchorVelocity;
            swing.y = 0f;
            velocity -= swing * Mathf.Min(1f, damping * dt);
            position += velocity * dt;

            Vector3 rope = position - anchor;
            float distance = rope.magnitude;
            if (distance <= length || distance < 1e-5f)
                return;
            Vector3 direction = rope / distance;
            position = anchor + direction * length;
            float outward = Vector3.Dot(velocity - anchorVelocity, direction) - paidOut;
            if (outward > 0f)
                velocity -= direction * outward;
        }

        void Search()
        {
            _nextSearch = Time.time + SearchInterval;
            Rigidbody best = null;
            Bounds bestBox = default;
            float nearest = _settings.reach * _settings.reach;
            int count = Physics.OverlapSphereNonAlloc(_end + Vector3.down * _settings.sling, _settings.reach + _settings.sling, s_Near,
                ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = s_Near[i].attachedRigidbody;
                s_Near[i] = null;
                if (body == null || body == best || !CanLift(body))
                    continue;
                Bounds box = _nearBox;
                if (body != _near && !BodyBox.TryMeasure(body, out box))
                    continue;
                Vector3 hold = body.transform.TransformPoint(HoldPoint(body, box));
                float distance = (hold + Vector3.up * _settings.sling - _end).sqrMagnitude;
                if (distance > nearest)
                    continue;
                nearest = distance;
                best = body;
                bestBox = box;
            }
            _nearBox = bestBox;
            SetReady(best);
        }

        void SetReady(Rigidbody body)
        {
            _near = body;
            _ready.Set(body != null);
        }

        static bool IsLiftable(Rigidbody body) => body != null && !body.isKinematic && body.gameObject.activeInHierarchy;

        bool CanLift(Rigidbody body)
        {
            if (!IsLiftable(body) || IsCarried(body))
                return false;
            body.TryGetComponent(out ObjectTags tags);
            return TagFilter.Matches(_settings.tags, tags)
                && !(body.TryGetComponent(out XRBaseInteractable held) && held.isSelected);
        }

        // On its upper side straight above its middle, so that it hangs the way it stands.
        static Vector3 HoldPoint(Rigidbody body, Bounds box)
        {
            Vector3 up = body.transform.InverseTransformDirection(Vector3.up);
            int axis = UpAxis(up);
            Vector3 point = body.centerOfMass;
            point[axis] = up[axis] > 0f ? box.max[axis] : box.min[axis];
            return point;
        }

        static int UpAxis(Vector3 up)
        {
            float x = Mathf.Abs(up.x), y = Mathf.Abs(up.y), z = Mathf.Abs(up.z);
            return y >= x && y >= z ? 1 : x >= z ? 0 : 2;
        }

        void LateUpdate()
        {
            Vector3 top = _transform.position;
            Vector3 end;
            if (_load != null)
            {
                // The load is drawn between two physics steps, and the ropes go where it is drawn.
                Vector3 hold = _load.transform.TransformPoint(_hold);
                end = Vector3.MoveTowards(hold, top, _settings.sling);
                DrawSlings(end);
            }
            else
            {
                float step = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
                end = Vector3.Lerp(_before, _end, step);
            }
            _slings[0].enabled = _slings[1].enabled = _load != null;
            _rope.SetPosition(0, top);
            _rope.SetPosition(1, end);
            if (_hook != null)
            {
                Vector3 rope = top - end;
                _hook.SetPositionAndRotation(end, rope.sqrMagnitude > 1e-6f
                    ? Quaternion.FromToRotation(Vector3.up, rope) * _transform.rotation
                    : _transform.rotation);
            }
            if (_settings.ring)
                DrawRing(end);
        }

        void DrawSlings(Vector3 end)
        {
            Transform load = _load.transform;
            Vector3 hold = _hold;
            int axis = UpAxis(load.InverseTransformDirection(Vector3.up));
            int a = (axis + 1) % 3, b = (axis + 2) % 3;
            float widest = _settings.sling * WidestSling;
            for (int i = 0; i < 4; i++)
            {
                // Around the upper side, so 0 and 2 lie across from each other.
                Vector3 corner = hold;
                corner[a] = i == 0 || i == 3 ? _loadBox.min[a] : _loadBox.max[a];
                corner[b] = i < 2 ? _loadBox.min[b] : _loadBox.max[b];
                _corners[i] = load.TransformPoint(hold + new Vector3(
                    Mathf.Clamp(corner.x - hold.x, -widest, widest),
                    Mathf.Clamp(corner.y - hold.y, -widest, widest),
                    Mathf.Clamp(corner.z - hold.z, -widest, widest)));
            }
            for (int i = 0; i < 2; i++)
            {
                _slings[i].SetPosition(0, _corners[i]);
                _slings[i].SetPosition(1, end);
                _slings[i].SetPosition(2, _corners[i + 2]);
            }
        }

        void DrawRing(Vector3 end)
        {
            float radius = RingRadius;
            Vector3 from = end;
            if (_load != null)
            {
                Vector3 half = _loadBox.extents;
                half[UpAxis(_load.transform.InverseTransformDirection(Vector3.up))] = 0f;
                radius = Mathf.Max(RingRadius, half.magnitude);
                from = _load.worldCenterOfMass;
            }
            int count = Physics.RaycastNonAlloc(from, Vector3.down, s_Hits, RingDistance, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            int nearest = -1;
            for (int i = 0; i < count; i++)
            {
                if (_load != null && s_Hits[i].rigidbody == _load)
                    continue;
                if (nearest < 0 || s_Hits[i].distance < s_Hits[nearest].distance)
                    nearest = i;
            }
            _ring.enabled = nearest >= 0;
            if (nearest < 0)
                return;
            _ring.transform.SetPositionAndRotation(s_Hits[nearest].point + s_Hits[nearest].normal * RingGap, Quaternion.LookRotation(s_Hits[nearest].normal));
            _ring.transform.localScale = Vector3.one * radius;
            _ring.startColor = _ring.endColor = _near != null ? s_RingReady : s_Ring;
        }

        LineRenderer CreateLine(string part, int points, float width, Color color)
        {
            var line = new GameObject(part).AddComponent<LineRenderer>();
            line.transform.SetParent(_transform, false);
            line.sharedMaterial = _material;
            line.widthMultiplier = width;
            line.positionCount = points;
            line.startColor = line.endColor = color;
            // The material is made for see-through trajectories.
            var solid = new MaterialPropertyBlock();
            solid.SetColor(s_TintId, Color.white);
            line.SetPropertyBlock(solid);
            line.numCornerVertices = points > 2 ? 2 : 0;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = LightProbeUsage.Off;
            line.reflectionProbeUsage = ReflectionProbeUsage.Off;
            line.enabled = part == "Rope";
            return line;
        }

        LineRenderer CreateRing()
        {
            LineRenderer ring = CreateLine("Ring", RingPoints, RingWidth, s_Ring);
            ring.useWorldSpace = false;
            ring.loop = true;
            // Lies flat instead of turning towards the eyes.
            ring.alignment = LineAlignment.TransformZ;
            for (int i = 0; i < RingPoints; i++)
            {
                float angle = i * 2f * Mathf.PI / RingPoints;
                ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f));
            }
            return ring;
        }

        // Keeps Play mode clean when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCarrying() => s_Carrying.Clear();
    }
}
