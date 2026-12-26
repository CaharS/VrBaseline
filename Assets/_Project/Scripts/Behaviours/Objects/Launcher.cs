using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Throws pooled projectiles on a ballistic arc so they land at a random point around the target,
    // optionally drawing each one's predicted path until it leaves that path (a header) or lands.
    [CatalogBehaviour("launcher", typeof(LauncherSettings), Description = "Keeps throwing objects at a spot.")]
    public class Launcher : MonoBehaviour, ICatalogBehaviour, INeedsSpawner, INeedsMaterial, IPortProvider
    {
        const float TrajectoryWidth = 0.02f;
        const int TrajectorySegments = 32;
        // The path hides once the projectile is this far from it, after a hit.
        const float TrajectoryTolerance = 0.4f;

        int _poolSize;
        Vector3 _targetOffset;
        float _landingRadius;
        float _heightSpread;
        Vector2 _flightTime;
        float _maxSpin;
        bool _autoFire;
        float _interval;
        float _despawnHeight;
        bool _showTrajectory;
        // The path is drawn down to this height (the field).
        float _trajectoryFloor;

        Transform _muzzle;
        Transform _target;
        Material _trajectoryMaterial;
        IObjectSpawner _spawner;
        string _projectileTemplate;
        Rigidbody[] _pool;
        LineRenderer[] _lines;
        Vector3[] _points;
        Shot[] _shots;
        int _next;
        float _nextFireTime;

        struct Shot
        {
            public bool Tracking;
            public float FixedTime;
            public float Duration;
            public Vector3 Start;
            public Vector3 Velocity;
            public Vector3 Gravity;
        }

        public bool ShowTrajectory
        {
            get => _showTrajectory;
            set
            {
                _showTrajectory = value;
                if (_lines == null)
                    return;
                for (int i = 0; i < _lines.Length; i++)
                    _lines[i].enabled = value && _shots[i].Tracking;
            }
        }

        public void SetSpawner(IObjectSpawner spawner) => _spawner = spawner;

        public void SetMaterial(Material material) => _trajectoryMaterial = material;

        // The projectile and pool size are fixed once the launcher has started; the rest applies live.
        public void Configure(object settings)
        {
            var launcher = (LauncherSettings)settings;
            _projectileTemplate = launcher.projectile;
            _poolSize = launcher.poolSize;
            _targetOffset = launcher.targetOffset;
            _landingRadius = launcher.landingRadius;
            _heightSpread = launcher.heightSpread;
            _flightTime = new Vector2(launcher.minFlightTime, Mathf.Max(launcher.minFlightTime, launcher.maxFlightTime));
            _maxSpin = launcher.maxSpin;
            _autoFire = launcher.autoFire;
            _interval = launcher.interval;
            _despawnHeight = launcher.despawnHeight;
            _trajectoryFloor = launcher.trajectoryFloor;
            ShowTrajectory = launcher.showTrajectory;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("fire", (EventSignal signal) => Fire(), "shoots");
            ports.Input("autoFire", value => _autoFire = value > 0.5f, "keeps shooting", true);
            ports.Input("showTrajectory", value => ShowTrajectory = value > 0.5f, isSwitch: true, wire: "shows where it aims");
        }

        void Awake()
        {
            _muzzle = transform;
        }

        Rigidbody CreateProjectile()
        {
            GameObject created = _spawner?.Spawn(_projectileTemplate, _muzzle.position, Quaternion.identity);
            return created != null ? created.GetComponent<Rigidbody>() : null;
        }

        void CreatePool()
        {
            _pool = new Rigidbody[_poolSize];
            _lines = new LineRenderer[_poolSize];
            _shots = new Shot[_poolSize];
            _points = new Vector3[TrajectorySegments + 1];
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = CreateProjectile();
                if (_pool[i] == null)
                {
                    Debug.LogWarning("Launcher has no projectile with a body: " + name, this);
                    _pool = null;
                    _lines = null;
                    enabled = false;
                    return;
                }
                _pool[i].gameObject.SetActive(false);
                _lines[i] = CreateLine(i);
            }
        }

        LineRenderer CreateLine(int index)
        {
            var line = new GameObject("Trajectory " + index).AddComponent<LineRenderer>();
            line.transform.SetParent(transform, false);
            line.sharedMaterial = _trajectoryMaterial;
            line.widthMultiplier = TrajectoryWidth;
            line.positionCount = _points.Length;
            line.useWorldSpace = true;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            line.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            line.enabled = false;
            return line;
        }

        void Start()
        {
            CreatePool();
            if (Camera.main != null)
                _target = Camera.main.transform;
            _nextFireTime = Time.time + _interval;
        }

        void OnDestroy()
        {
            if (_pool == null)
                return;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i] != null)
                    Destroy(_pool[i].gameObject);
            }
        }

        void Update()
        {
            if (_autoFire && Time.time >= _nextFireTime)
                Fire();

            for (int i = 0; i < _pool.Length; i++)
            {
                Rigidbody body = _pool[i];
                if (body.gameObject.activeSelf && body.position.y < _despawnHeight)
                    body.gameObject.SetActive(false);
                if (_shots[i].Tracking && !OnPredictedPath(body, _shots[i]))
                {
                    _shots[i].Tracking = false;
                    _lines[i].enabled = false;
                }
            }
        }

        // Compared at the last physics step, so the rendered position's interpolation does not count as drift.
        bool OnPredictedPath(Rigidbody body, in Shot shot)
        {
            if (!body.gameObject.activeSelf)
                return false;
            float elapsed = Time.fixedTime - shot.FixedTime;
            if (elapsed > shot.Duration)
                return false;
            Vector3 expected = PointAt(shot.Start, shot.Velocity, shot.Gravity, elapsed);
            return (body.position - expected).sqrMagnitude <= TrajectoryTolerance * TrajectoryTolerance;
        }

        public void Fire()
        {
            _nextFireTime = Time.time + _interval;
            if (_target == null || _pool == null)
                return;

            int index = _next;
            Rigidbody body = _pool[index];
            _next = (_next + 1) % _pool.Length;

            Vector2 spread = Random.insideUnitCircle * _landingRadius;
            Vector3 landing = _target.position + _targetOffset
                              + new Vector3(spread.x, Random.Range(-_heightSpread, _heightSpread), spread.y);
            float time = Random.Range(_flightTime.x, _flightTime.y);
            Vector3 start = _muzzle.position;
            Vector3 gravity = body.useGravity ? Physics.gravity : Vector3.zero;

            body.gameObject.SetActive(true);
            body.transform.SetPositionAndRotation(start, Random.rotation);
            body.position = start;
            Vector3 velocity = LaunchVelocity(start, landing, time, gravity);
            body.linearVelocity = velocity;
            body.angularVelocity = Random.insideUnitSphere * _maxSpin;

            float duration = TimeToHeight(start.y, velocity.y, gravity.y, _trajectoryFloor);
            if (duration <= 0f)
                duration = time;
            _shots[index] = new Shot
            {
                Tracking = true,
                FixedTime = Time.fixedTime,
                Duration = duration,
                Start = start,
                Velocity = velocity,
                Gravity = gravity,
            };
            LineRenderer line = _lines[index];
            for (int i = 0; i < _points.Length; i++)
                _points[i] = PointAt(start, velocity, gravity, duration * i / (_points.Length - 1));
            line.SetPositions(_points);
            line.enabled = _showTrajectory;
        }

        internal static Vector3 PointAt(Vector3 start, Vector3 velocity, Vector3 gravity, float time) =>
            start + velocity * time + 0.5f * time * time * gravity;

        // Later time at which the arc comes down to the height; 0 when it never does.
        internal static float TimeToHeight(float startY, float velocityY, float gravityY, float height)
        {
            if (gravityY >= 0f)
                return 0f;
            float discriminant = velocityY * velocityY - 2f * gravityY * (startY - height);
            if (discriminant < 0f)
                return 0f;
            return (-velocityY - Mathf.Sqrt(discriminant)) / gravityY;
        }

        // p = p0 + v*t + g*t^2/2 solved for v. Drag is ignored, so projectiles should have no linear damping.
        internal static Vector3 LaunchVelocity(Vector3 from, Vector3 to, float time, Vector3 gravity) =>
            (to - from) / time - 0.5f * time * gravity;
    }
}
