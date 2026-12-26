using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Drives on four springs that stand on the ground: it climbs ramps, jumps off them, pushes loose things and can tip
    // over. The wheels only show what the springs do. Lying helpless or after a deep fall, it goes back to where it last
    // stood well, or to the last place it was told to remember.
    [CatalogBehaviour("car", typeof(CarSettings), Description = "Drives on the ground and jumps off ramps. Parts named front-left, front-right, back-left and back-right are its wheels.",
        Motion = ObjectMotion.Free)]
    [RequireComponent(typeof(Rigidbody))]
    public class Car : MonoBehaviour, ICatalogBehaviour, IPortProvider, IDrivable
    {
        const int Wheels = 4;
        const int FrontWheels = 2;
        static readonly string[] s_WheelNames = { "front-left", "front-right", "back-left", "back-right" };

        const float WheelAngle = 35f;
        const float SteerTime = 0.12f;
        const float ReverseShare = 0.5f;
        // How much the wheels can change in a second: sideways as a share of gravity, turning in radians.
        const float SideGrip = 1.3f;
        const float TurnGrip = 30f;
        const float SpringDamping = 0.65f;
        // Of the wheel's radius, below the hull.
        const float Clearance = 0.8f;
        // Calmer than a solid block of its size.
        const float Inertia = 1.6f;
        // Ground steeper than this, as the height of its normal, gives no hold.
        const float SteepestGround = 0.5f;
        const float LevellingInAir = 60f;
        const float DampingInAir = 6f;

        const float StandsWell = 0.7f;
        const float LiesTipped = 0.3f;
        const float KeepTime = 0.5f;
        const float HelplessTime = 1.2f;
        const float HelplessSpeed = 0.05f;
        const float StillTime = 0.5f;
        const float StillSpeed = 0.01f;
        const float Lift = 0.004f;

        const float BumpSpeed = 0.4f;
        const float BumpPause = 0.25f;
        const float ContactOffset = 0.003f;

        static readonly RaycastHit[] s_Hits = new RaycastHit[16];
        static PhysicsMaterial s_Slippery;

        readonly ValuePort _speed = new ValuePort();
        readonly EventPort _bumped = new EventPort();
        readonly EventPort _returned = new EventPort();

        readonly Transform[] _wheels = new Transform[Wheels];
        // In the car's space, with the springs half pressed.
        readonly Vector3[] _axles = new Vector3[Wheels];
        readonly Quaternion[] _wheelRest = new Quaternion[Wheels];
        // From fully pressed down to fully stretched.
        readonly float[] _drops = new float[Wheels];

        CarSettings _settings = new CarSettings();
        Transform _transform;
        Rigidbody _body;
        bool _complete;
        float _wheelBase;
        float _throttle;
        float _steer;
        float _steered;
        bool _brake;
        bool _powered = true;
        float _along;
        float _spin;
        float _still;
        float _helpless;
        float _sinceKept;
        float _standHeight;
        float _nextBump;
        // Two places where it stood well, the older one at least half a second ago.
        Pose _kept;
        Pose _older;
        Pose? _remembered;

        public bool Flies => false;
        public int Jumps { get; private set; }

        public void Configure(object settings)
        {
            _settings = (CarSettings)settings;
            var hull = gameObject.AddComponent<BoxCollider>();
            hull.size = _settings.size;
            hull.center = new Vector3(0f, _settings.wheelRadius * Clearance + _settings.size.y * 0.5f, 0f);
            hull.sharedMaterial = Slippery();
            hull.contactOffset = ContactOffset;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("throttle", value => _throttle = PastDeadZone(value), wire: "drives, -1 back to 1 ahead");
            ports.Input("steer", value => _steer = PastDeadZone(value), wire: "steers, -1 left to 1 right");
            ports.Input("brake", value => _brake = value > 0.5f, "brakes", true);
            ports.Input("power", value => _powered = value > 0.5f, "has power", true);
            ports.Input("remember", (EventSignal _) => _remembered = Here(), "remembers this place");
            ports.Input("goBack", (EventSignal _) => GoBack(), "goes back to that place");
            ports.Output("speed", _speed, "its speed");
            ports.Output("bumped", _bumped, "bumps into something");
            ports.Output("returned", _returned, "is put back");
        }

        // Either stick steers.
        public void Drive(in VehicleControls controls)
        {
            _throttle = controls.Gas - controls.Brake;
            _steer = Mathf.Clamp(controls.Left.x + controls.Right.x, -1f, 1f);
        }

        public void Place(Vector3 position, Quaternion rotation)
        {
            _remembered = null;
            _throttle = _steer = 0f;
            Move(new Pose(position, rotation));
        }

        void Awake()
        {
            _transform = transform;
            _body = GetComponent<Rigidbody>();
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.angularDamping = 0f;
            _body.maxAngularVelocity = 20f;
            // Low, or it would tip over in every corner.
            _body.centerOfMass = new Vector3(0f, _settings.wheelRadius, 0f);
            Vector3 squared = Vector3.Scale(_settings.size, _settings.size);
            _body.inertiaTensor = new Vector3(squared.y + squared.z, squared.x + squared.z, squared.x + squared.y) * (_body.mass / 12f * Inertia);
            _body.inertiaTensorRotation = Quaternion.identity;
            _complete = FindWheels();
            _kept = _older = Here();
            _standHeight = _kept.position.y;
        }

        void OnEnable()
        {
            ObjectRules.Changed += ApplyRules;
            ApplyRules();
        }

        void OnDisable() => ObjectRules.Changed -= ApplyRules;

        void ApplyRules() => _body.useGravity = ObjectRules.Gravity;

        bool FindWheels()
        {
            for (int i = 0; i < Wheels; i++)
            {
                Transform wheel = _transform.Find(s_WheelNames[i]);
                if (wheel == null)
                {
                    Debug.LogWarning($"Car needs a part named {s_WheelNames[i]}: {name}", this);
                    return false;
                }
                _wheels[i] = wheel;
                _axles[i] = wheel.localPosition;
                _wheelRest[i] = wheel.localRotation;
                _drops[i] = _settings.springs;
            }
            _wheelBase = Mathf.Max(0.01f, _axles[0].z - _axles[FrontWheels].z);
            return true;
        }

        static PhysicsMaterial Slippery()
        {
            if (s_Slippery == null)
            {
                s_Slippery = new PhysicsMaterial("Car")
                {
                    dynamicFriction = 0f,
                    staticFriction = 0f,
                    frictionCombine = PhysicsMaterialCombine.Minimum,
                    hideFlags = HideFlags.DontSave,
                };
            }
            return s_Slippery;
        }

        float PastDeadZone(float value)
        {
            float past = Mathf.InverseLerp(_settings.deadZone, 1f, Mathf.Abs(value));
            return value < 0f ? -past : past;
        }

        void FixedUpdate()
        {
            if (!_complete)
                return;
            bool idle = !_powered || _throttle == 0f && _steer == 0f;
            if (_body.IsSleeping())
            {
                if (idle)
                    return;
                _body.WakeUp();
            }

            float dt = Time.fixedDeltaTime;
            _steered = Mathf.MoveTowards(_steered, _powered ? _steer : 0f, dt / SteerTime);
            Quaternion rotation = _body.rotation;
            Vector3 up = rotation * Vector3.up;
            int standing = Stand(rotation, up, out Vector3 ground);
            if (standing > 0 && ground.y > SteepestGround)
                Roll(rotation * Vector3.forward, up, ground, standing / (float)Wheels, dt);
            else
                LevelOut(up, dt);
            _speed.Set(_settings.speed > 0f ? Mathf.Clamp01(Mathf.Abs(_along) / _settings.speed) : 0f);
            Watch(standing, up, idle, dt);
        }

        // Every wheel is a spring between the car and what is below it. Four half pressed ones carry its weight.
        int Stand(Quaternion rotation, Vector3 up, out Vector3 ground)
        {
            Vector3 position = _body.position;
            float gravity = Physics.gravity.magnitude;
            float full = _settings.springs * 2f;
            float damping = SpringDamping * Mathf.Sqrt(gravity / _settings.springs) * 0.5f;
            // Without gravity the wheels hold on to the ground as hard as its weight would have pressed them.
            float hold = _body.useGravity ? 0f : gravity * 0.25f;
            int standing = 0;
            ground = Vector3.zero;
            for (int i = 0; i < Wheels; i++)
            {
                Vector3 axle = position + rotation * _axles[i];
                if (!TryFindGround(axle + up * _settings.springs, -up, full, out RaycastHit hit))
                {
                    _drops[i] = full;
                    continue;
                }
                _drops[i] = hit.distance;
                standing++;
                ground += hit.normal;
                float pressed = 1f - hit.distance / full;
                float push = gravity * 0.5f * pressed - Vector3.Dot(_body.GetPointVelocity(axle), up) * damping;
                push = Mathf.Max(0f, push) - hold;
                if (push != 0f)
                    _body.AddForceAtPosition(up * (push * _body.mass), axle);
            }
            ground.Normalize();
            return standing;
        }

        bool TryFindGround(Vector3 from, Vector3 down, float distance, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            int count = Physics.SphereCastNonAlloc(from, _settings.wheelRadius, down, s_Hits, distance, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (s_Hits[i].distance >= best || s_Hits[i].rigidbody == _body)
                    continue;
                best = s_Hits[i].distance;
                nearest = s_Hits[i];
            }
            return best < float.MaxValue;
        }

        void Roll(Vector3 nose, Vector3 up, Vector3 ground, float hold, float dt)
        {
            Vector3 forward = Vector3.ProjectOnPlane(nose, ground).normalized;
            Vector3 right = Vector3.Cross(ground, forward);
            Vector3 velocity = _body.linearVelocity;
            _along = Vector3.Dot(velocity, forward);
            float wanted = Accelerate(_settings, _along, _powered ? _throttle : 0f, _brake, dt);
            float grip = SideGrip * Physics.gravity.magnitude * dt;
            float aside = Mathf.Clamp(-Vector3.Dot(velocity, right), -grip, grip);
            // Slopes neither slow it down nor pull it away.
            Vector3 pull = _body.useGravity ? Physics.gravity * dt : Vector3.zero;
            float ahead = wanted - _along - Vector3.Dot(pull, forward);
            aside -= Vector3.Dot(pull, right);
            _body.AddForce((forward * ahead + right * aside) * hold, ForceMode.VelocityChange);

            float turn = TurnRate(_steered, _along, _wheelBase, _settings.turnSpeed) - Vector3.Dot(_body.angularVelocity, up);
            _body.AddTorque(up * (Mathf.Clamp(turn, -TurnGrip * dt, TurnGrip * dt) * hold), ForceMode.VelocityChange);
        }

        // Lands on its wheels after a jump, most of the time.
        void LevelOut(Vector3 up, float dt) =>
            _body.AddTorque((Vector3.Cross(up, Vector3.up) * LevellingInAir - _body.angularVelocity * DampingInAir) * dt, ForceMode.VelocityChange);

        // The speed after this step. Against the way it rolls, the throttle is a brake first.
        internal static float Accelerate(CarSettings settings, float speed, float throttle, bool brake, float dt)
        {
            float wanted = brake ? 0f : throttle * settings.speed * (throttle < 0f ? ReverseShare : 1f);
            float time = brake || wanted * speed < 0f ? settings.brakeTime : settings.easeTime;
            return time > 0f ? Mathf.MoveTowards(speed, wanted, settings.speed / time * dt) : wanted;
        }

        // In radians per second: as tight as the wheels allow when slow, limited when fast, and mirrored backwards.
        internal static float TurnRate(float steer, float speed, float wheelBase, float most)
        {
            float limit = most * Mathf.Deg2Rad;
            return steer * Mathf.Clamp(speed / wheelBase * Mathf.Tan(WheelAngle * Mathf.Deg2Rad), -limit, limit);
        }

        void Watch(int standing, Vector3 up, bool idle, float dt)
        {
            Vector3 position = _body.position;
            float speed = _body.linearVelocity.magnitude;
            if (standing == Wheels && up.y > StandsWell)
            {
                _standHeight = position.y;
                _helpless = 0f;
                _sinceKept += dt;
                if (_sinceKept > KeepTime)
                {
                    _sinceKept = 0f;
                    _older = _kept;
                    _kept = Here();
                }
                // Nothing would ever let it rest: the springs keep pushing.
                _still = idle && speed < StillSpeed && _body.angularVelocity.magnitude < StillSpeed * 10f ? _still + dt : 0f;
                if (_still > StillTime)
                    _body.Sleep();
                return;
            }
            _still = 0f;
            _helpless = speed < HelplessSpeed && (standing < Wheels - 1 || up.y < LiesTipped) ? _helpless + dt : 0f;
            bool fell = _settings.returnAfterFall > 0f && position.y < _standHeight - _settings.returnAfterFall;
            if (fell || _helpless > HelplessTime)
                GoBack();
        }

        Pose Here() => new Pose(_body.position, _body.rotation);

        void GoBack()
        {
            Move(_remembered ?? _older);
            Jumps++;
            _returned.Raise(new EventSignal(gameObject, _body.position));
        }

        void Move(Pose place)
        {
            _kept = _older = place;
            _standHeight = place.position.y;
            _along = _still = _helpless = _sinceKept = 0f;
            place.position += Vector3.up * Lift;
            _transform.SetPositionAndRotation(place.position, place.rotation);
            _body.position = place.position;
            _body.rotation = place.rotation;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.WakeUp();
            Physics.SyncTransforms();
        }

        void OnCollisionEnter(Collision collision)
        {
            if (Time.time < _nextBump || Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal)) < BumpSpeed)
                return;
            _nextBump = Time.time + BumpPause;
            _bumped.Raise(new EventSignal(gameObject, collision.GetContact(0).point));
        }

        void Update()
        {
            if (!_complete || _body.IsSleeping())
                return;
            _spin = Mathf.Repeat(_spin + _along * Time.deltaTime / _settings.wheelRadius * Mathf.Rad2Deg, 360f);
            Quaternion roll = Quaternion.Euler(_spin, 0f, 0f);
            Quaternion steer = Quaternion.Euler(0f, _steered * WheelAngle, 0f);
            for (int i = 0; i < Wheels; i++)
            {
                Vector3 axle = _axles[i];
                axle.y += _settings.springs - _drops[i];
                _wheels[i].SetLocalPositionAndRotation(axle, (i < FrontWheels ? steer * roll : roll) * _wheelRest[i]);
            }
        }
    }
}
