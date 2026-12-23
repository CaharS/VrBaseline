using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Drops the player off narrow edges the character controller still stands on, and lets the fall
    // run until the ground below. The arms steer it. Small steps are left to the gravity provider. Method, fade,
    // steering and gravity come from the player settings.
    public class FallDetector : MonoBehaviour
    {
        // Landing faster than this hurts; about a storey.
        public const float HardLandingSpeed = 8f;

        const float LandingProbeLift = 0.1f;
        // The upright body that stops at walls while drifting.
        const float BodyRadius = 0.25f;
        const float WallGap = 0.05f;

        [SerializeField] XROrigin _origin;
        [SerializeField] PlayerRig _rig;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;

        [Header("Detection")]
        [SerializeField] LayerMask _groundMask = 1;
        [SerializeField] float _footProbeHeight = 0.3f;
        [Tooltip("Combined: both methods must report no ground this long.")]
        [SerializeField] float _graceTime = 0.25f;
        [Tooltip("No detection this long after start, landing or respawn, while tracking settles.")]
        [SerializeField] float _armDelay = 1f;

        [Header("Fall")]
        [SerializeField] float _fadeTime = 0.3f;
        [Tooltip("Free fall without air drag: speed keeps growing until landing.")]
        [SerializeField] float _gravity = 10f;
        [Tooltip("Ground at most this far down is a step, not a fall. A fall in turn does not land on anything this close to its start, which is the edge just left.")]
        [FormerlySerializedAs("_minLandingDrop")]
        [SerializeField] float _stepHeight = 0.3f;

        Transform _originTransform;
        Transform _head;
        CharacterController _body;
        GravityProvider _gravityProvider;
        bool _gravityProviderEnabled;
        float _armedAt;
        float _unsupportedTime;
        bool _falling;
        float _fallStartY;
        float _fallSpeed;
        Vector3 _drift;
        bool _fadedOut;

        // Speed at the landing.
        public event Action<float> Landed;

        public float FallSpeed => _falling ? _fallSpeed : 0f;

        void Awake()
        {
            _originTransform = _origin.transform;
            _head = _origin.Camera.transform;
            _body = _origin.GetComponent<CharacterController>();
            if (_rig == null)
                _rig = FindAnyObjectByType<PlayerRig>();
            _gravityProvider = _origin.GetComponentInChildren<GravityProvider>(true);
        }

        void OnEnable()
        {
            if (_respawner != null)
                _respawner.Respawned += OnRespawned;
            Arm();
        }

        void OnDisable()
        {
            if (_respawner != null)
                _respawner.Respawned -= OnRespawned;
            if (_falling)
                StopFalling();
            if (_fadedOut)
            {
                _fadedOut = false;
                if (_fader != null)
                    _fader.SetAlpha(0f);
            }
        }

        void Update()
        {
            PlayerSettings settings = _rig.Settings;
            // A hand on a hold or a seat carries the player and also catches a fall.
            bool gravity = GravityActive(settings) && !_rig.IsSupported;
            if (_falling)
            {
                if (gravity)
                    Fall(settings.steerFall);
                else
                    StopFalling();
                return;
            }

            if (!gravity || Time.time < _armedAt)
            {
                _unsupportedTime = 0f;
                return;
            }

            bool headSupported = HeadSupported();
            bool feetSupported = FeetSupported();
            switch (settings.fallDetection)
            {
                case FallDetectionMethod.HeadRay:
                    if (!headSupported)
                        StartFalling(settings);
                    break;
                case FallDetectionMethod.FootEstimate:
                    if (!feetSupported)
                        StartFalling(settings);
                    break;
                default:
                    _unsupportedTime = headSupported || feetSupported ? 0f : _unsupportedTime + Time.deltaTime;
                    if (_unsupportedTime >= _graceTime)
                        StartFalling(settings);
                    break;
            }
        }

        // Flying with the move provider pauses gravity, as XRI's gravity provider does.
        static bool GravityActive(PlayerSettings settings) => settings.gravity && !(settings.fly && settings.smoothMove);

        bool HeadSupported()
        {
            Vector3 head = _head.position;
            float distance = Mathf.Max(head.y - _originTransform.position.y, 0f) + _stepHeight;
            return Physics.Raycast(head, Vector3.down, distance, _groundMask, QueryTriggerInteraction.Ignore);
        }

        bool FeetSupported() => FootSupported(-1f) || FootSupported(1f);

        bool FootSupported(float side) =>
            Physics.Raycast(_rig.Body.Foot(side) + Vector3.up * _footProbeHeight, Vector3.down, _footProbeHeight + _stepHeight, _groundMask, QueryTriggerInteraction.Ignore);

        void StartFalling(PlayerSettings settings)
        {
            Vector3 head = _head.position;
            Debug.Log($"Fall detected by {settings.fallDetection} at ({head.x:F2}, {head.z:F2})");
            _falling = true;
            _fallStartY = _originTransform.position.y;
            _fallSpeed = 0f;
            _drift = Vector3.zero;
            // Keeps the speed when the gravity provider already started dropping the body.
            if (_body != null)
                _fallSpeed = Mathf.Max(0f, -_body.velocity.y);
            _rig.SetFalling(true);
            // The body ignores every collider while falling, so the provider would pull it through the ground.
            if (_gravityProvider != null)
            {
                _gravityProviderEnabled = _gravityProvider.enabled;
                _gravityProvider.enabled = false;
            }
            if (settings.fadeOnFall && _fader != null)
            {
                _fadedOut = true;
                _fader.FadeTo(1f, _fadeTime);
            }
        }

        void Fall(bool steers)
        {
            float deltaTime = Time.deltaTime;
            if (steers)
                Drift(deltaTime);
            _fallSpeed += _gravity * deltaTime;
            float step = _fallSpeed * deltaTime;

            Vector3 head = _head.position;
            float originY = _originTransform.position.y;
            var probe = new Vector3(head.x, originY + LandingProbeLift, head.z);
            if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, step + LandingProbeLift, _groundMask,
                    QueryTriggerInteraction.Ignore)
                && hit.point.y < _fallStartY - _stepHeight || PassedLastGround(head, originY, out hit))
            {
                float speed = _fallSpeed;
                _originTransform.position += Vector3.up * (hit.point.y - originY);
                Physics.SyncTransforms();
                Debug.Log($"Landed after {_fallStartY - hit.point.y:F1} m at {speed:F1} m/s");
                StopFalling();
                Arm();
                Landed?.Invoke(speed);
                return;
            }

            _originTransform.position += Vector3.down * step;
        }

        // Along walls, never into them.
        void Drift(float deltaTime)
        {
            _drift = FallSteering.Drift(_drift, _rig.Body.FallDirection, _fallSpeed, deltaTime);
            if (Blocked(deltaTime, out Vector3 wall))
            {
                wall.y = 0f;
                _drift -= Vector3.Project(_drift, wall);
                if (Blocked(deltaTime, out _))
                    _drift = Vector3.zero;
            }
            _originTransform.position += _drift * deltaTime;
        }

        bool Blocked(float deltaTime, out Vector3 wall)
        {
            wall = Vector3.zero;
            float speed = _drift.magnitude;
            if (speed < 0.01f)
                return false;
            Vector3 top = _head.position;
            var bottom = new Vector3(top.x, Mathf.Min(top.y, _originTransform.position.y + _stepHeight + BodyRadius), top.z);
            if (!Physics.CapsuleCast(bottom, top, BodyRadius, _drift / speed, out RaycastHit hit, speed * deltaTime + WallGap, _groundMask, QueryTriggerInteraction.Ignore))
                return false;
            wall = hit.normal;
            return true;
        }

        // Below the lowest ground there is only the void: whatever was passed on the way was the floor after all.
        bool PassedLastGround(Vector3 head, float originY, out RaycastHit passed)
        {
            passed = default;
            if (originY > _fallStartY - _stepHeight)
                return false;
            var from = new Vector3(head.x, _fallStartY + LandingProbeLift, head.z);
            return !Physics.Raycast(new Vector3(head.x, originY, head.z), Vector3.down, Mathf.Infinity, _groundMask, QueryTriggerInteraction.Ignore)
                && Physics.Raycast(from, Vector3.down, out passed, from.y - originY, _groundMask, QueryTriggerInteraction.Ignore);
        }

        void StopFalling()
        {
            _falling = false;
            _fallSpeed = 0f;
            _rig.SetFalling(false);
            if (_gravityProvider != null)
            {
                _gravityProvider.enabled = _gravityProviderEnabled;
                _gravityProvider.ResetFallForce();
            }
            if (_fadedOut)
            {
                _fadedOut = false;
                if (_fader != null)
                    _fader.FadeTo(0f, _fadeTime);
            }
        }

        void OnRespawned()
        {
            if (_falling)
                StopFalling();
            Arm();
        }

        void Arm()
        {
            _armedAt = Time.time + _armDelay;
            _unsupportedTime = 0f;
        }

        void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying)
                return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_rig.Body.Foot(-1f), 0.04f);
            Gizmos.DrawWireSphere(_rig.Body.Foot(1f), 0.04f);
            Gizmos.DrawLine(_head.position, _head.position + Vector3.down * 3f);
        }
    }
}
