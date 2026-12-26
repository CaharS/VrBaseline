using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Experience settings panel on the inside of the forearm that carries the panels, between the wrist and the elbow.
    // Shows while it is turned toward the eyes, or when toggled with the button. Controls are generated from ExperienceSettings, and after them come the
    // player's own measures, which belong to no experience.
    public class WristSettingsPanel : MonoBehaviour, IValueTurner
    {
        const int RowsPerPage = 8;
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

        readonly List<Vector2Int> _pages = new List<Vector2Int>();

        Transform _transform;
        ExperienceSettingsSource _source;
        // Missing in test scenes, which have no hub to go back to.
        ExperienceSession _session;
        ExperienceSaver _saver;
        List<SettingSection> _sections;
        int _bodySection;
        SettingsPanelView _view;
        float _showCos;
        float _hideCos;
        int _page;
        bool _visible;
        bool _looking;
        bool _pinned;
        bool _suppressed;
        bool _togglePressed;
        // A value follows the hand: where the experience was after the last change, -1 before the first one.
        int _turnRevision;
        float _turnStep;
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
            if (_view != null)
                _view.ShowPanelHand(right);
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
            if (visible)
                Place();
            if (_view != null)
                _view.Root.SetActive(visible);
            if (_pointer != null)
            {
                _pointer.SetInUse(this, visible);
                _pointer.PanelAtWrist = visible;
            }

            if (visible)
            {
                _source.SettingsApplied -= OnSettingsApplied;
                _source.SettingsApplied += OnSettingsApplied;
                _view.ShowExperienceButtons(_session != null && !_session.InHub, _session != null && _session.Editing);
                _view.RealThings.Show(_source.Settings.player.realThings);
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
            _saver = FindAnyObjectByType<ExperienceSaver>();
            _sections = new List<SettingSection>(SettingsSchema.Build(typeof(ExperienceSettings)));
            _bodySection = _sections.Count;
            _sections.AddRange(SettingsSchema.Build(typeof(BodyMeasures)));
            for (int s = 0; s < _sections.Count; s++)
            {
                for (int start = 0; start < _sections[s].Fields.Count; start += RowsPerPage)
                    _pages.Add(new Vector2Int(s, start));
            }

            Camera eventCamera = _head != null ? _head.GetComponent<Camera>() : null;
            _view = new SettingsPanelView(_transform, _metersPerUnit, RowsPerPage, eventCamera, _pointer, this, _furniture, OnRowChange, OnPageChange,
                () => OnSessionButton(_saver.Leave), () => OnSessionButton(_session.Restart),
                () => OnSessionButton(() => _session.SetEditing(!_session.Editing)),
                () => _pointer.SetPanelsOnRight(!_pointer.PanelsOnRight), () => OnSessionButton(_measuring.Begin));
            _view.ShowPanelHand(_pointer.PanelsOnRight);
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

            object settings = Settings;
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
            if (_source != null && TryGetField(row, out SettingField field))
                Change(field, settings => field.Change(settings, direction));
        }

        bool ShowsBody => _pages[_page].x >= _bodySection;

        // What the page on show changes.
        object Settings => ShowsBody ? _body.Measures : _source.Settings;

        void Change(SettingField field, Action<object> edit)
        {
            if (ShowsBody)
            {
                edit(_body.Measures);
                _body.Apply();
                RefreshValues();
                return;
            }
            // While playing a change is only tried out; while editing it becomes part of the experience.
            if (_session != null && _session.Editing)
            {
                _session.Document.ChangeSettings("Change " + field.Label, edit);
                return;
            }
            edit(_source.Settings);
            _source.Apply();
        }

        bool IValueTurner.StartTurn(int place)
        {
            TryGetField(place, out SettingField field);
            _turnRevision = -1;
            _turnStep = field.Kind == SettingKind.Number ? field.StepNow(Settings) : 0f;
            return field.HasTenths;
        }

        bool IValueTurner.Turn(int place, int count, bool tenths)
        {
            if (count == 0)
                return false;
            TryGetField(place, out SettingField field);
            object settings = Settings;
            object before = field.GetValue(settings);
            field.Turn(settings, count, tenths, _turnStep);
            object after = field.GetValue(settings);
            field.SetValue(settings, before);
            if (Equals(after, before))
                return false;
            // All of it is one step to undo.
            ExperienceDocument document = _session != null && _session.Editing && !ShowsBody ? _session.Document : null;
            using (document != null && document.Revision == _turnRevision ? document.GroupWithLast("Change " + field.Label) : null)
                Change(field, changed => field.SetValue(changed, after));
            _turnRevision = document != null ? document.Revision : -1;
            return true;
        }

        void IValueTurner.EndTurn()
        {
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
            RefreshValues();
            _view.RealThings.Show(_source.Settings.player.realThings);
        }

        void RefreshValues()
        {
            object settings = Settings;
            for (int i = 0; i < RowsPerPage; i++)
            {
                if (TryGetField(i, out SettingField field))
                    _view.RefreshValue(i, field, settings);
            }
        }
    }
}
