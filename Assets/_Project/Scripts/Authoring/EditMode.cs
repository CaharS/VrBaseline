using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Switches between playing and editing the open experience, and brings the tools out while editing.
    public class EditMode : MonoBehaviour
    {
        const string StartHint = "Trigger selects and pulls handles, grip carries";

        [SerializeField] ExperienceSession _session;
        [SerializeField] EditNavigation _navigation;
        [SerializeField] EditTools _tools;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Camera _camera;
        [Tooltip("The bar is put above this controller.")]
        [SerializeField] Vector3 _barPosition = new Vector3(0f, 0.11f, 0.02f);
        [SerializeField] Vector3 _barAngles = new Vector3(50f, 0f, 0f);
        [SerializeField] float _metersPerUnit = 0.0006f;
        [SerializeField] InputAction _toggleAction = new InputAction("Edit", InputActionType.Button,
            "<XRController>{RightHand}/{SecondaryButton}", "hold(duration=1)");

        EditBarView _bar;
        Transform _barAnchor;
        float _shownStep;

        void OnEnable()
        {
            _session.Changed += OnSessionChanged;
            _navigation.Changed += RefreshBar;
            _tools.Changed += RefreshBar;
            _pointer.HandChanged += PlaceBar;
            _toggleAction.performed += OnToggle;
            _toggleAction.Enable();
        }

        void OnDisable()
        {
            _session.Changed -= OnSessionChanged;
            _navigation.Changed -= RefreshBar;
            _tools.Changed -= RefreshBar;
            _pointer.HandChanged -= PlaceBar;
            _toggleAction.performed -= OnToggle;
            _toggleAction.Disable();
        }

        void Update()
        {
            if (_bar == null || !_tools.enabled)
                return;
            // The steps get coarser while the player grows.
            if (_tools.SnapStep != _shownStep)
                RefreshBar();
            if (_tools.HasSelection)
                _bar.ShowSize(_tools.SelectedSize);
        }

        void OnToggle(InputAction.CallbackContext context) => Switch();

        void Switch()
        {
            if (_session.InHub)
                return;
            if (_tools.enabled)
                _tools.Finish();
            _session.SetEditing(!_session.Editing);
        }

        void OnSessionChanged()
        {
            bool editing = _session.Editing;
            if (editing && _tools.enabled)
                _tools.Restart();
            _navigation.enabled = editing;
            _tools.enabled = editing;
            if (editing && _bar == null)
                CreateBar();
            if (_bar != null)
                _bar.Root.SetActive(editing);
            _pointer.SetInUse(this, editing);
            RefreshBar();
        }

        void CreateBar()
        {
            _barAnchor = new GameObject("Edit Bar") { layer = LayerMask.NameToLayer("UI") }.transform;
            PlaceBar();
            _bar = new EditBarView(_barAnchor, _metersPerUnit, _camera, _navigation.SetMode, _tools.ToggleSnap,
                _tools.Undo, _tools.Redo, _tools.Copy, _tools.Delete, _tools.TogglePhysics, _tools.MoveStart, Switch);
        }

        // The same place above either controller.
        void PlaceBar()
        {
            if (_barAnchor == null)
                return;
            _barAnchor.SetParent(_pointer.PanelHand, false);
            _barAnchor.SetLocalPositionAndRotation(_barPosition, Quaternion.Euler(_barAngles));
        }

        void RefreshBar()
        {
            if (_bar == null || !_tools.enabled || _session.Document == null)
                return;
            ExperienceDocument document = _session.Document;
            _bar.ShowMode(_navigation.Mode);
            _shownStep = _tools.SnapStep;
            _bar.ShowSnap(_tools.Snaps, _shownStep);
            _bar.ShowPhysics(_tools.HasPhysics);
            _bar.ShowSelection(_tools.SelectedName);
            string hint = !string.IsNullOrEmpty(_tools.Hint) ? _tools.Hint
                : document.UndoLabel != null ? "Last: " + document.UndoLabel : StartHint;
            _bar.ShowSteps(document.UndoLabel != null, document.RedoLabel != null, hint);
        }
    }
}
