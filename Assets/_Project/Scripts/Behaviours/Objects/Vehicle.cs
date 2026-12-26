using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Hovers: forward/back, sideways, up/down and turning, eased but not simulated. It holds its height, stops at
    // walls, slides along them and pushes loose objects. Levers reach it through value links, a vehicle body directly.
    [CatalogBehaviour("vehicle", typeof(VehicleSettings), Description = "Hovers and carries whoever is on it. Levers and wheels steer it.",
        Motion = ObjectMotion.Free)]
    [RequireComponent(typeof(Rigidbody))]
    public class Vehicle : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider, IDrivable
    {
        const float Skin = 0.02f;
        const int MaxSlides = 3;
        const int MaxPushes = 4;
        const float PushMargin = 0.001f;
        // Room above the driver's eyes, so the vehicle stops before their head goes into something.
        const float HeadRoom = 0.2f;

        static readonly RaycastHit[] s_Hits = new RaycastHit[32];
        static readonly Collider[] s_Overlaps = new Collider[32];

        readonly ValuePort _speed = new ValuePort();
        readonly EventPort _bumped = new EventPort();

        VehicleSettings _settings = new VehicleSettings();
        Transform _transform;
        Rigidbody _body;
        Vector3 _hullCenter;
        Vector3 _hullHalf;
        BoxCollider _hull;
        float _throttle;
        float _strafe;
        float _lift;
        float _turn;
        bool _brake;
        bool _powered = true;
        // Speeds in vehicle space, turn in degrees per second.
        float _forwardSpeed;
        float _sideSpeed;
        float _upSpeed;
        float _turnSpeed;
        bool _touching;

        public bool Flies => true;
        public int Jumps => 0;

        public void Configure(object settings) => _settings = (VehicleSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Input("throttle", value => _throttle = PastDeadZone(value), wire: "goes ahead, -1 back to 1 ahead");
            ports.Input("strafe", value => _strafe = PastDeadZone(value), wire: "goes sideways, -1 left to 1 right");
            ports.Input("lift", value => _lift = PastDeadZone(value), wire: "climbs, -1 down to 1 up");
            ports.Input("turn", value => _turn = PastDeadZone(value), wire: "turns, -1 left to 1 right");
            ports.Input("brake", value => _brake = value > 0.5f, "brakes", true);
            ports.Input("power", value => _powered = value > 0.5f, "has power", true);
            ports.Output("speed", _speed, "its speed");
            ports.Output("bumped", _bumped, "bumps into something");
        }

        // Like the sticks of a drone: one pushes it along, the other turns it and takes it up and down.
        public void Drive(in VehicleControls controls)
        {
            _strafe = controls.Left.x;
            _throttle = controls.Left.y;
            _turn = Finer(controls.Right.x);
            _lift = Finer(controls.Right.y);
        }

        // Small corrections stay small, and a stick pushed aside does not also climb a little.
        static float Finer(float value) => value * Mathf.Abs(value);

        public void Place(Vector3 position, Quaternion rotation)
        {
            _forwardSpeed = _sideSpeed = _upSpeed = _turnSpeed = 0f;
            _transform.SetPositionAndRotation(position, rotation);
            _body.position = position;
            _body.rotation = rotation;
            Physics.SyncTransforms();
        }

        void Awake()
        {
            _transform = transform;
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void Start() => MeasureHull();

        float PastDeadZone(float value)
        {
            float past = Mathf.InverseLerp(_settings.deadZone, 1f, Mathf.Abs(value));
            return value < 0f ? -past : past;
        }

        // One box around every solid part and whoever sits in it; parts that move on their own (levers) count
        // where they start.
        void MeasureHull()
        {
            BodyBox.TryMeasure(_body, out Bounds hull);
            Matrix4x4 toLocal = _transform.worldToLocalMatrix;
            foreach (Seat seat in GetComponentsInChildren<Seat>())
                hull.Encapsulate(toLocal.MultiplyPoint3x4(seat.transform.TransformPoint(0f, seat.EyeHeight + HeadRoom, 0f)));
            _hullCenter = hull.center;
            _hullHalf = hull.extents;

            // Only asked how deep it is in something; it never touches anything itself.
            _hull = new GameObject("Hull").AddComponent<BoxCollider>();
            _hull.transform.SetParent(_transform, false);
            _hull.isTrigger = true;
            _hull.excludeLayers = ~0;
            _hull.center = _hullCenter;
            _hull.size = _hullHalf * 2f;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            bool driving = _powered && !_brake;
            float time = _brake ? _settings.brakeTime : _settings.easeTime;
            Ease(ref _forwardSpeed, driving ? _throttle : 0f, _settings.speed, time, dt);
            Ease(ref _sideSpeed, driving ? _strafe : 0f, _settings.speed, time, dt);
            Ease(ref _upSpeed, driving ? _lift : 0f, _settings.liftSpeed, time, dt);
            Ease(ref _turnSpeed, driving ? _turn : 0f, _settings.turnSpeed, _brake ? _settings.brakeTime : _settings.turnTime, dt);

            if (_forwardSpeed == 0f && _sideSpeed == 0f && _upSpeed == 0f && _turnSpeed == 0f)
            {
                _speed.Set(0f);
                return;
            }

            Vector3 position = _body.position;
            Quaternion rotation = _body.rotation;

            // A corner turning into a wall pushes the vehicle away from it. The sweep below cannot see a wall it
            // starts inside of, so the vehicle must never be left in one.
            Quaternion turned = rotation * Quaternion.AngleAxis(_turnSpeed * dt, Vector3.up);
            Vector3 free = position;
            bool blocked = PushOut(ref free, turned, out bool stuck);
            if (stuck)
            {
                _turnSpeed = 0f;
            }
            else
            {
                position = free;
                rotation = turned;
                _body.MoveRotation(rotation);
                Vector3 slides = Quaternion.AngleAxis(-_turnSpeed * dt * _settings.drift, Vector3.up) * new Vector3(_sideSpeed, 0f, _forwardSpeed);
                _sideSpeed = slides.x;
                _forwardSpeed = slides.z;
                if (blocked)
                    _body.MovePosition(position);
            }

            Vector3 wanted = rotation * new Vector3(_sideSpeed, _upSpeed, _forwardSpeed) * dt;
            if (wanted != Vector3.zero)
            {
                Vector3 moved = Slide(position, rotation, wanted, out bool hit);
                blocked |= hit;
                _body.MovePosition(position + moved);
                if (hit)
                {
                    // Keep only the speed that was really reached, so it eases off again from there.
                    Vector3 local = Quaternion.Inverse(rotation) * moved / dt;
                    _forwardSpeed = Shrink(_forwardSpeed, local.z);
                    _sideSpeed = Shrink(_sideSpeed, local.x);
                    _upSpeed = Shrink(_upSpeed, local.y);
                }
            }

            if (blocked && !_touching)
                _bumped.Raise(new EventSignal(gameObject, position));
            _touching = blocked;
            _speed.Set(_settings.speed > 0f ? Mathf.Sqrt(_forwardSpeed * _forwardSpeed + _sideSpeed * _sideSpeed) / _settings.speed : 0f);
        }

        static void Ease(ref float current, float input, float max, float time, float dt) =>
            current = time > 0f
                ? Mathf.MoveTowards(current, input * max, max / time * dt)
                : input * max;

        static float Shrink(float speed, float reached) =>
            speed >= 0f ? Mathf.Clamp(reached, 0f, speed) : Mathf.Clamp(reached, speed, 0f);

        Vector3 Slide(Vector3 position, Quaternion rotation, Vector3 wanted, out bool hit)
        {
            hit = false;
            Vector3 moved = Vector3.zero;
            Vector3 remaining = wanted;
            for (int i = 0; i < MaxSlides; i++)
            {
                float distance = remaining.magnitude;
                if (distance < 1e-5f)
                    break;
                Vector3 direction = remaining / distance;
                if (!Cast(position + moved, rotation, direction, distance, out RaycastHit wall))
                {
                    moved += remaining;
                    break;
                }
                hit = true;
                Vector3 step = direction * Mathf.Clamp(wall.distance - Skin, 0f, distance);
                moved += step;
                remaining = Vector3.ProjectOnPlane(remaining - step, wall.normal);
                // Never slide back against the wanted direction out of a corner.
                if (Vector3.Dot(remaining, wanted) <= 0f)
                    break;
            }
            return moved;
        }

        // Starts with a slightly smaller box, so a surface it already touches is not an overlap.
        bool Cast(Vector3 position, Quaternion rotation, Vector3 direction, float distance, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            int count = Physics.BoxCastNonAlloc(position + rotation * _hullCenter, _hullHalf - Vector3.one * (Skin * 0.5f), direction,
                s_Hits, rotation, distance + Skin, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = s_Hits[i];
                // Distance 0 is something already inside the hull; blocking on it would trap the vehicle.
                if (candidate.distance <= 0f || candidate.distance >= best || !IsWall(candidate.collider)
                    || Vector3.Dot(candidate.normal, direction) > -1e-3f)
                    continue;
                best = candidate.distance;
                nearest = candidate;
            }
            return best < float.MaxValue;
        }

        // Moves the position out of every wall the hull is in. Stuck: there is no way out nearby.
        bool PushOut(ref Vector3 position, Quaternion rotation, out bool stuck)
        {
            bool touched = false;
            for (int push = 0; push < MaxPushes; push++)
            {
                if (!Deepest(position, rotation, out Vector3 way))
                {
                    stuck = false;
                    return touched;
                }
                touched = true;
                position += way;
            }
            stuck = Deepest(position, rotation, out _);
            return touched;
        }

        bool Deepest(Vector3 position, Quaternion rotation, out Vector3 way)
        {
            way = Vector3.zero;
            float deepest = 0f;
            int count = Physics.OverlapBoxNonAlloc(position + rotation * _hullCenter, _hullHalf, s_Overlaps, rotation,
                ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider wall = s_Overlaps[i];
                if (!IsWall(wall) || !Physics.ComputePenetration(_hull, position, rotation, wall, wall.transform.position,
                        wall.transform.rotation, out Vector3 direction, out float depth) || depth <= deepest)
                    continue;
                deepest = depth;
                way = direction * (depth + PushMargin);
            }
            return deepest > PushMargin;
        }

        // Loose objects are pushed by the moving body instead of stopping it.
        bool IsWall(Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            return body != _body && (body == null || body.isKinematic) && !other.transform.IsChildOf(_transform);
        }
    }
}
