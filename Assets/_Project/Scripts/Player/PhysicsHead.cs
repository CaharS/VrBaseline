using UnityEngine;

namespace VrBaseline.Player
{
    // Kinematic sphere that follows the headset so PhysX hits objects with the head's real velocity.
    // Lives on the body itself (callbacks need it there) and moves to the scene root on first Awake.
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public class PhysicsHead : MonoBehaviour
    {
        [SerializeField] Transform _target;
        [SerializeField] CharacterController _playerBody;
        [SerializeField] PhysicsHand[] _hands;
        [SerializeField] float _snapDistance = 0.5f;
        [Tooltip("Time constant of the head velocity estimate (s). Larger hides tracking jitter, adds lag.")]
        [SerializeField, Range(0.005f, 0.2f)] float _velocitySmoothing = 0.04f;
        [Tooltip("Adds head speed along the hit direction to the ball, times this. 0 = pure physics.")]
        [SerializeField, Range(0f, 2f)] float _hitAssist;
        [SerializeField] bool _logHits;

        Rigidbody _body;
        SphereCollider _collider;
        Transform _transform;
        Vector3 _lastCenter;
        Vector3 _velocity;

        public Vector3 Velocity => _velocity;

        public float HitAssist
        {
            get => _hitAssist;
            set => _hitAssist = Mathf.Clamp(value, 0f, 2f);
        }

        void Awake()
        {
            _transform = transform;
            _body = GetComponent<Rigidbody>();
            _collider = GetComponent<SphereCollider>();
            _body.isKinematic = true;
            _body.useGravity = false;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            // A rigidbody under a moving rig gets dragged by its parent; it must live at the scene root.
            _transform.SetParent(null, true);
        }

        void OnEnable()
        {
            Snap();
            // Ignore pairs are dropped whenever a collider is disabled, so they are re-applied on every enable.
            if (_playerBody != null && _playerBody.enabled)
                Physics.IgnoreCollision(_collider, _playerBody);
            for (int i = 0; i < _hands.Length; i++)
            {
                if (_hands[i] != null)
                    _hands[i].AddIgnoredCollider(_collider);
            }
        }

        void OnDisable()
        {
            for (int i = 0; i < _hands.Length; i++)
            {
                if (_hands[i] != null)
                    _hands[i].RemoveIgnoredCollider(_collider);
            }
        }

        void FixedUpdate()
        {
            Vector3 position = _target.position;
            Quaternion rotation = _target.rotation;
            if ((position - _body.position).sqrMagnitude > _snapDistance * _snapDistance)
            {
                Snap();
                return;
            }

            _body.MovePosition(position);
            _body.MoveRotation(rotation);

            float step = Time.fixedDeltaTime;
            Vector3 center = position + rotation * _collider.center;
            float blend = 1f - Mathf.Exp(-step / _velocitySmoothing);
            _velocity = Vector3.Lerp(_velocity, (center - _lastCenter) / step, blend);
            _lastCenter = center;
        }

        void OnCollisionEnter(Collision collision)
        {
            Rigidbody ball = collision.rigidbody;
            if (ball == null || ball.isKinematic)
                return;

            Vector3 direction = ball.worldCenterOfMass - _body.worldCenterOfMass;
            float distance = direction.magnitude;
            if (distance > 1e-4f)
                direction /= distance;
            float headAlong = Vector3.Dot(_velocity, direction);
            if (_hitAssist > 0f && headAlong > 0f)
                ball.linearVelocity += direction * (headAlong * _hitAssist);

            if (_logHits)
                Debug.Log($"[PhysicsHead] head {_velocity.magnitude:F2} m/s (along hit {headAlong:F2}), " +
                          $"impact {collision.relativeVelocity.magnitude:F2} m/s, " +
                          $"ball out {ball.linearVelocity.magnitude:F2} m/s, assist {_hitAssist:F2}", ball);
        }

        // Respawn or teleport: jump without a velocity so nothing in between gets hit.
        void Snap()
        {
            Vector3 position = _target.position;
            Quaternion rotation = _target.rotation;
            _body.position = position;
            _body.rotation = rotation;
            _transform.SetPositionAndRotation(position, rotation);
            _lastCenter = position + rotation * _collider.center;
            _velocity = Vector3.zero;
        }
    }
}
