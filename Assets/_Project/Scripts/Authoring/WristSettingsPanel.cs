using System;
using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The settings on the inside of the forearm that carries the panels, between the wrist and the elbow. They show
    // while they are turned toward the eyes, or when toggled with the button.
    public class WristSettingsPanel : MonoBehaviour
    {
        const float FrameRateInterval = 0.5f;
        // From the wrist to the panel, so that it never reaches over the hand.
        const float FromWrist = 0.015f;

        [SerializeField] Transform _head;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] PlayerBody _body;
        [SerializeField] BodyMeasuring _measuring;
        [SerializeField] RealFurniture _furniture;
        [SerializeField] bool _openOnWristLook = true;
        [SerializeField] float _showAngle = 35f;
        [SerializeField] float _hideAngle = 50f;
        [SerializeField] float _maxEyeDistance = 0.7f;
        [SerializeField] float _metersPerUnit = 0.00056f;
        [Tooltip("From the middle of the forearm to the panel.")]
        [SerializeField] float _fromArm = 0.045f;
        [SerializeField] InputAction _toggleAction = new InputAction("Settings Panel", InputActionType.Button,
            "<XRController>{LeftHand}/{PrimaryButton}");

        Transform _transform;
        SettingsPages _settings;
        float _showCos;
        float _hideCos;
        bool _visible;
        bool _looking;
        bool _pinned;
        bool _suppressed;
        bool _togglePressed;
        int _frames;
        float _frameTime;

        void Awake()
        {
            _transform = transform;
            if (_head == null && Camera.main != null)
                _head = Camera.main.transform;
            _showCos = Mathf.Cos(_showAngle * Mathf.Deg2Rad);
            _hideCos = Mathf.Cos(_hideAngle * Mathf.Deg2Rad);
            SetVisible(false);
        }

        void Start() => Place();

        void OnEnable()
        {
            _pointer.HandChanged += Place;
            _toggleAction.performed += OnTogglePerformed;
            _toggleAction.Enable();
        }

        void OnDisable()
        {
            _pointer.HandChanged -= Place;
            _toggleAction.performed -= OnTogglePerformed;
            _toggleAction.Disable();
            SetVisible(false);
            _pinned = false;
            _suppressed = false;
            _looking = false;
        }

        void Update()
        {
            _looking = _openOnWristLook && IsWristFacingEyes();
            if (!_looking)
                _suppressed = false;

            if (_togglePressed)
            {
                _togglePressed = false;
                if (_visible)
                {
                    _pinned = false;
                    _suppressed = _looking;
                }
                else
                {
                    _pinned = true;
                }
            }

            bool show = _pinned || _looking && !_suppressed;
            if (show != _visible)
                SetVisible(show);
            if (_visible)
                CountFrame();
        }

        // Along the forearm of whoever holds the controller straight. Both arms show it on the inside.
        void Place()
        {
            bool right = _pointer.PanelsOnRight;
            // On a short arm it is smaller, or it would reach beyond the elbow.
            float size = Mathf.Min(1f, _body.Estimate.ArmLength / ArmPose.UsualLength);
            Vector3 toElbow = ArmPose.HandToElbow.normalized;
            Vector3 inside = right ? Vector3.left : Vector3.right;
            Vector3 middle = ArmPose.HandToWrist + toElbow * (FromWrist + SettingsPanelView.Width * _metersPerUnit * size * 0.5f);
            _transform.SetParent(_pointer.PanelHand, false);
            _transform.SetLocalPositionAndRotation(middle + inside * _fromArm, Quaternion.LookRotation(-inside, Vector3.ProjectOnPlane(Vector3.up, toElbow)));
            _transform.localScale = Vector3.one * size;
            _settings?.ShowPanelHand(right);
        }

        void CountFrame()
        {
            _frames++;
            _frameTime += Time.unscaledDeltaTime;
            if (_frameTime < FrameRateInterval)
                return;
            _settings.SetFrameRate(Mathf.RoundToInt(_frames / _frameTime));
            _frames = 0;
            _frameTime = 0f;
        }

        void OnTogglePerformed(InputAction.CallbackContext context) => _togglePressed = true;

        bool IsWristFacingEyes()
        {
            if (_head == null)
                return false;

            Vector3 toEyes = _head.position - _transform.position;
            float distance = toEyes.magnitude;
            if (distance > _maxEyeDistance || distance < 0.01f)
                return false;

            Vector3 direction = toEyes / distance;
            float threshold = _looking ? _hideCos : _showCos;
            // The canvas is read from its -Z side.
            return Vector3.Dot(-_transform.forward, direction) > threshold
                   && Vector3.Dot(_head.forward, -direction) > threshold;
        }

        void SetVisible(bool visible)
        {
            if (visible && !EnsureBuilt())
            {
                Debug.LogWarning("WristSettingsPanel: no ExperienceSettingsSource in the scene.", this);
                visible = false;
                _pinned = false;
                _suppressed = true;
            }

            _visible = visible;
            if (visible)
                Place();
            _settings?.Show(visible);
            if (_pointer != null)
            {
                _pointer.SetInUse(this, visible);
                _pointer.PanelAtWrist = visible;
            }
        }

        bool EnsureBuilt()
        {
            if (_settings != null)
                return true;
            var source = FindAnyObjectByType<ExperienceSettingsSource>();
            if (source == null)
                return false;

            var session = FindAnyObjectByType<ExperienceSession>();
            var saver = FindAnyObjectByType<ExperienceSaver>();
            Camera eventCamera = _head != null ? _head.GetComponent<Camera>() : null;
            _settings = new SettingsPages(_transform, _metersPerUnit, eventCamera, _pointer, source, session, _body, _furniture, new SettingsPages.Actions
            {
                Leave = () => OnSessionButton(saver.Leave),
                Restart = () => OnSessionButton(session.Restart),
                Edit = () => OnSessionButton(() => session.SetEditing(!session.Editing)),
                SwitchHand = () => _pointer.SetPanelsOnRight(!_pointer.PanelsOnRight),
                Measure = () => OnSessionButton(_measuring.Begin),
            });
            _settings.ShowPanelHand(_pointer.PanelsOnRight);
            return true;
        }

        void OnSessionButton(Action action)
        {
            _pinned = false;
            _suppressed = _looking;
            action();
        }
    }
}
