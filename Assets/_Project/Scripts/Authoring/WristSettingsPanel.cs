using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Experience settings panel on the left wrist. Shows while the wrist is turned toward the eyes,
    // or when toggled with the button. Controls are generated from ExperienceSettings.
    public class WristSettingsPanel : MonoBehaviour
    {
        const int RowsPerPage = 8;
        const float FrameRateInterval = 0.5f;

        [SerializeField] Transform _head;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] bool _openOnWristLook = true;
        [SerializeField] float _showAngle = 35f;
        [SerializeField] float _hideAngle = 50f;
        [SerializeField] float _maxEyeDistance = 0.7f;
        [SerializeField] float _metersPerUnit = 0.0006f;
        [SerializeField] InputAction _toggleAction = new InputAction("Settings Panel", InputActionType.Button,
            "<XRController>{LeftHand}/{PrimaryButton}");

        readonly List<Vector2Int> _pages = new List<Vector2Int>();

        Transform _transform;
        ExperienceSettingsSource _source;
        // Missing in test scenes, which have no hub to go back to.
        ExperienceSession _session;
        IReadOnlyList<SettingSection> _sections;
        SettingsPanelView _view;
        float _showCos;
        float _hideCos;
        int _page;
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

        void OnEnable()
        {
            _toggleAction.performed += OnTogglePerformed;
            _toggleAction.Enable();
        }

        void OnDisable()
        {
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

        void CountFrame()
        {
            _frames++;
            _frameTime += Time.unscaledDeltaTime;
            if (_frameTime < FrameRateInterval)
                return;
            _view.SetFrameRate(Mathf.RoundToInt(_frames / _frameTime));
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
            if (_view != null)
                _view.Root.SetActive(visible);
            if (_pointer != null)
                _pointer.SetInUse(this, visible);

            if (visible)
            {
                _source.SettingsApplied -= OnSettingsApplied;
                _source.SettingsApplied += OnSettingsApplied;
                _view.ShowExperienceButtons(_session != null && !_session.InHub, _session != null && _session.Editing);
                ShowPage(_page);
            }
            else if (_source != null)
            {
                _source.SettingsApplied -= OnSettingsApplied;
            }
        }

        bool EnsureBuilt()
        {
            if (_source == null)
                _source = FindAnyObjectByType<ExperienceSettingsSource>();
            if (_source == null)
                return false;
            if (_view != null)
                return true;

            _session = FindAnyObjectByType<ExperienceSession>();
            _sections = SettingsSchema.Build(typeof(ExperienceSettings));
            for (int s = 0; s < _sections.Count; s++)
            {
                for (int start = 0; start < _sections[s].Fields.Count; start += RowsPerPage)
                    _pages.Add(new Vector2Int(s, start));
            }

            Camera eventCamera = _head != null ? _head.GetComponent<Camera>() : null;
            _view = new SettingsPanelView(_transform, _metersPerUnit, RowsPerPage, eventCamera, OnRowChange, OnPageChange,
                () => OnSessionButton(_session.ReturnToHub), () => OnSessionButton(_session.Restart),
                () => OnSessionButton(() => _session.SetEditing(!_session.Editing)));
            return true;
        }

        void ShowPage(int page)
        {
            if (_pages.Count == 0)
                return;

            _page = (page % _pages.Count + _pages.Count) % _pages.Count;
            Vector2Int entry = _pages[_page];
            SettingSection section = _sections[entry.x];
            _view.SetTitle(_pages.Count > 1 ? $"{section.Title}  {_page + 1}/{_pages.Count}" : section.Title);

            object settings = _source.Settings;
            for (int i = 0; i < RowsPerPage; i++)
            {
                int fieldIndex = entry.y + i;
                if (fieldIndex < section.Fields.Count)
                    _view.ShowRow(i, section.Fields[fieldIndex], settings);
                else
                    _view.HideRow(i);
            }
        }

        bool TryGetField(int row, out SettingField field)
        {
            Vector2Int entry = _pages[_page];
            IReadOnlyList<SettingField> fields = _sections[entry.x].Fields;
            int index = entry.y + row;
            field = index < fields.Count ? fields[index] : null;
            return field != null;
        }

        void OnRowChange(int row, int direction)
        {
            if (_source == null || !TryGetField(row, out SettingField field))
                return;

            // While playing a change is only tried out; while editing it becomes part of the experience.
            if (_session != null && _session.Editing)
            {
                _session.Document.ChangeSettings("Change " + field.Label, settings => field.Change(settings, direction));
                return;
            }
            field.Change(_source.Settings, direction);
            _source.Apply();
        }

        void OnPageChange(int direction) => ShowPage(_page + direction);

        void OnSessionButton(Action action)
        {
            _pinned = false;
            _suppressed = _looking;
            action();
        }

        void OnSettingsApplied()
        {
            object settings = _source.Settings;
            for (int i = 0; i < RowsPerPage; i++)
            {
                if (TryGetField(i, out SettingField field))
                    _view.RefreshValue(i, field, settings);
            }
        }
    }
}
