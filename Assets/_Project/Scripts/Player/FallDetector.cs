using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    public class FallDetector : MonoBehaviour
    {
        [SerializeField] XROrigin _origin;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;
        [SerializeField] TMP_Text _label;

        [Header("Detection")]
        [SerializeField] FallDetectionMethod _method = FallDetectionMethod.Combined;
        [SerializeField] LayerMask _groundMask = 1;
        [Tooltip("Ground may be this far below the tracking floor and still count as support.")]
        [SerializeField] float _groundMargin = 0.1f;
        [SerializeField] float _footSpacing = 0.1f;
        [Tooltip("Eye to neck offset in head space.")]
        [SerializeField] Vector3 _neckOffset = new Vector3(0f, -0.12f, -0.09f);
        [Tooltip("The body turns with the head only beyond this yaw difference.")]
        [SerializeField, Range(0f, 90f)] float _bodyYawDeadZone = 45f;
        [SerializeField] float _footProbeHeight = 0.3f;
        [Tooltip("Combined: both methods must report no ground this long.")]
        [SerializeField] float _graceTime = 0.25f;
        [Tooltip("No detection this long after start or respawn, while tracking settles.")]
        [SerializeField] float _armDelay = 1f;

        [Header("Fall")]
        [SerializeField] bool _fadeOnFall = true;
        [SerializeField] float _fadeTime = 0.3f;
        [Tooltip("With fade on: respawn this long after the fall starts instead of waiting for the reset height.")]
        [SerializeField] float _fadedRespawnDelay = 0.8f;
        [SerializeField] float _gravity = 9.81f;
        [SerializeField] float _maxFallSpeed = 40f;
        [SerializeField] InputAction _cycleAction = new InputAction("Cycle Fall Detection", InputActionType.Button,
            "<XRController>{RightHand}/{SecondaryButton}");

        Transform _originTransform;
        Transform _head;
        CharacterController _body;
        int _bodyExcludeLayers;
        string[] _labels;
        FallDetectionMethod _shownMethod;
        Vector3 _bodyForward = Vector3.forward;
        Vector3 _leftFoot;
        Vector3 _rightFoot;
        float _armedAt;
        float _unsupportedTime;
        bool _falling;
        float _fallStart;
        float _fallSpeed;
        bool _respawnRequested;

        public FallDetectionMethod Method
        {
            get => _method;
            set => _method = value;
        }

        void Awake()
        {
            _originTransform = _origin.transform;
            _head = _origin.Camera.transform;
            _body = _origin.GetComponent<CharacterController>();
            string[] names = System.Enum.GetNames(typeof(FallDetectionMethod));
            _labels = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
                _labels[i] = "Fall detection: " + names[i] + "\n<size=60%>right B to switch</size>";
            ShowMethod();
        }

        void OnEnable()
        {
            _cycleAction.performed += OnCyclePerformed;
            _cycleAction.Enable();
            if (_respawner != null)
                _respawner.Respawned += OnRespawned;
            Arm();
        }

        void OnDisable()
        {
            _cycleAction.performed -= OnCyclePerformed;
            _cycleAction.Disable();
            if (_respawner != null)
                _respawner.Respawned -= OnRespawned;
            if (_falling)
            {
                StopFalling();
                if (_fader != null)
                    _fader.SetAlpha(0f);
            }
        }

        void Update()
        {
            if (_method != _shownMethod)
                ShowMethod();

            if (_falling)
            {
                Fall();
                return;
            }

            UpdateFeet();
            if (Time.time < _armedAt)
                return;

            bool headSupported = HeadSupported();
            bool feetSupported = FeetSupported();
            switch (_method)
            {
                case FallDetectionMethod.HeadRay:
                    if (!headSupported)
                        StartFalling();
                    break;
                case FallDetectionMethod.FootEstimate:
                    if (!feetSupported)
                        StartFalling();
                    break;
                default:
                    _unsupportedTime = headSupported || feetSupported ? 0f : _unsupportedTime + Time.deltaTime;
                    if (_unsupportedTime >= _graceTime)
                        StartFalling();
                    break;
            }
        }

        bool HeadSupported()
        {
            Vector3 head = _head.position;
            float distance = Mathf.Max(head.y - _originTransform.position.y, 0f) + _groundMargin;
            return Physics.Raycast(head, Vector3.down, distance, _groundMask, QueryTriggerInteraction.Ignore);
        }

        bool FeetSupported()
        {
            float distance = _footProbeHeight + _groundMargin;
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

        void StartFalling()
        {
            Vector3 head = _head.position;
            Debug.Log($"Fall detected by {_method} at ({head.x:F2}, {head.z:F2})");
            _falling = true;
            _fallStart = Time.time;
            _fallSpeed = 0f;
            _respawnRequested = false;
            if (_body != null)
            {
                _bodyExcludeLayers = _body.excludeLayers;
                _body.excludeLayers = ~0;
            }
            if (_fadeOnFall && _fader != null)
                _fader.FadeTo(1f, _fadeTime);
        }

        void Fall()
        {
            float deltaTime = Time.deltaTime;
            _fallSpeed = Mathf.Min(_fallSpeed + _gravity * deltaTime, _maxFallSpeed);
            _originTransform.position += Vector3.down * (_fallSpeed * deltaTime);

            if (_fadeOnFall && !_respawnRequested && _respawner != null
                && Time.time - _fallStart >= _fadeTime + _fadedRespawnDelay)
            {
                _respawnRequested = true;
                _respawner.Respawn();
            }
        }

        void StopFalling()
        {
            _falling = false;
            _fallSpeed = 0f;
            if (_body != null)
                _body.excludeLayers = _bodyExcludeLayers;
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

        void OnCyclePerformed(InputAction.CallbackContext context)
        {
            _method = (FallDetectionMethod)(((int)_method + 1) % _labels.Length);
        }

        void ShowMethod()
        {
            _shownMethod = _method;
            if (_label != null)
                _label.text = _labels[(int)_method];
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
