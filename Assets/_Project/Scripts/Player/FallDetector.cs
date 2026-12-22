using System;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Drops the player off narrow edges the character controller still stands on, and lets the fall
    // run until the ground below. Small steps are left to the gravity provider. Method, fade and gravity
    // come from the player settings.
    public class FallDetector : MonoBehaviour
    {
        // Landing faster than this hurts; about a storey.
        public const float HardLandingSpeed = 8f;

        const float LandingProbeLift = 0.1f;

        [SerializeField] XROrigin _origin;
        [SerializeField] PlayerRig _rig;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;

        [Header("Detection")]
        [SerializeField] LayerMask _groundMask = 1;
        [SerializeField] float _footSpacing = 0.1f;
        [Tooltip("Eye to neck offset in head space.")]
        [SerializeField] Vector3 _neckOffset = new Vector3(0f, -0.12f, -0.09f);
        [Tooltip("The body turns with the head only beyond this yaw difference.")]
        [SerializeField, Range(0f, 90f)] float _bodyYawDeadZone = 45f;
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
        Vector3 _bodyForward = Vector3.forward;
        Vector3 _leftFoot;
        Vector3 _rightFoot;
        float _armedAt;
        float _unsupportedTime;
        bool _falling;
        float _fallStartY;
        float _fallSpeed;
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
                    Fall();
                else
                    StopFalling();
                return;
            }

            UpdateFeet();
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

        bool FeetSupported()
        {
            float distance = _footProbeHeight + _stepHeight;
            return Physics.Raycast(_leftFoot, Vector3.down, distance, _groundMask, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(_rightFoot, Vector3.down, distance, _groundMask, QueryTriggerInteraction.Ignore);
        }

        void UpdateFeet()
        {
            Quaternion headRotation = _head.rotation;
            Vector3 look = headRotation * Vector3.forward;
            Vector3 flat = new Vector3(look.x, 0f, look.z);
            // Looking straight up or down: the head's up vector still points along the body.
            if (flat.sqrMagnitude < 0.25f)
            {
                Vector3 up = headRotation * Vector3.up;
                flat = look.y < 0f ? new Vector3(up.x, 0f, up.z) : new Vector3(-up.x, 0f, -up.z);
            }
            if (flat.sqrMagnitude > 0.0001f)
            {
                flat.Normalize();
                float angle = Vector3.SignedAngle(_bodyForward, flat, Vector3.up);
                float excess = Mathf.Abs(angle) - _bodyYawDeadZone;
                if (excess > 0f)
                    _bodyForward = Quaternion.AngleAxis(Mathf.Sign(angle) * excess, Vector3.up) * _bodyForward;
            }

            Vector3 neck = _head.position + headRotation * _neckOffset;
            neck.y = _originTransform.position.y + _footProbeHeight;
            Vector3 side = Vector3.Cross(Vector3.up, _bodyForward) * _footSpacing;
            _leftFoot = neck - side;
            _rightFoot = neck + side;
        }

        void StartFalling(PlayerSettings settings)
        {
            Vector3 head = _head.position;
            Debug.Log($"Fall detected by {settings.fallDetection} at ({head.x:F2}, {head.z:F2})");
            _falling = true;
            _fallStartY = _originTransform.position.y;
            _fallSpeed = 0f;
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

        void Fall()
        {
            float deltaTime = Time.deltaTime;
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
            Vector3 look = _head.forward;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                _bodyForward = look.normalized;
        }

        void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying)
                return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(_leftFoot, 0.04f);
            Gizmos.DrawWireSphere(_rightFoot, 0.04f);
            Gizmos.DrawLine(_head.position, _head.position + Vector3.down * 3f);
        }
    }
}
