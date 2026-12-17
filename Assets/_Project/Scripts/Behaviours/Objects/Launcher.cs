using UnityEngine;
using UnityEngine.InputSystem;

namespace VrBaseline.Behaviours.Objects
{
    // Throws pooled projectiles on a ballistic arc so they land at a random point around the target.
    public class Launcher : MonoBehaviour
    {
        [SerializeField] Rigidbody _projectile;
        [SerializeField, Range(1, 8)] int _poolSize = 3;
        [SerializeField] Transform _muzzle;
        [Tooltip("Optional. When empty, the main camera (the player's head) is the target.")]
        [SerializeField] Transform _target;
        [SerializeField] Vector3 _targetOffset;
        [SerializeField, Min(0f)] float _landingRadius = 0.7f;
        [SerializeField, Min(0f)] float _heightSpread = 0.15f;
        [SerializeField] Vector2 _flightTime = new Vector2(1.3f, 1.8f);
        [SerializeField, Min(0f)] float _maxSpin = 6f;
        [SerializeField] bool _autoFire = true;
        [SerializeField, Min(0.5f)] float _interval = 4f;
        [Tooltip("Projectiles that fall below this height (off the field) are put away.")]
        [SerializeField] float _despawnHeight = -10f;
        [SerializeField] InputAction _fireAction = new InputAction("Fire", InputActionType.Button,
            "<XRController>{RightHand}/{PrimaryButton}");

        Rigidbody[] _pool;
        int _next;
        float _nextFireTime;

        void Awake()
        {
            if (_muzzle == null)
                _muzzle = transform;
            _pool = new Rigidbody[_poolSize];
            for (int i = 0; i < _pool.Length; i++)
            {
                _pool[i] = Instantiate(_projectile, _muzzle.position, Quaternion.identity);
                _pool[i].gameObject.SetActive(false);
            }
        }

        void Start()
        {
            if (_target == null && Camera.main != null)
                _target = Camera.main.transform;
            _nextFireTime = Time.time + _interval;
        }

        void OnEnable()
        {
            _fireAction.performed += OnFirePressed;
            _fireAction.Enable();
        }

        void OnDisable()
        {
            _fireAction.performed -= OnFirePressed;
            _fireAction.Disable();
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
                if (_pool[i].gameObject.activeSelf && _pool[i].position.y < _despawnHeight)
                    _pool[i].gameObject.SetActive(false);
            }
        }

        void OnFirePressed(InputAction.CallbackContext context) => Fire();

        public void Fire()
        {
            _nextFireTime = Time.time + _interval;
            if (_target == null)
                return;

            Rigidbody body = _pool[_next];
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
            body.linearVelocity = LaunchVelocity(start, landing, time, gravity);
            body.angularVelocity = Random.insideUnitSphere * _maxSpin;
        }

        // p = p0 + v*t + g*t^2/2 solved for v. Drag is ignored, so projectiles should have no linear damping.
        internal static Vector3 LaunchVelocity(Vector3 from, Vector3 to, float time, Vector3 gravity) =>
            (to - from) / time - 0.5f * time * gravity;
    }
}
