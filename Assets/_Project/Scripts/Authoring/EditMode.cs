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
        const float ShelfGap = 12f;

        [SerializeField] ExperienceSession _session;
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] ExperienceSaver _saver;
        [SerializeField] EditNavigation _navigation;
        [SerializeField] EditTools _tools;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Camera _camera;
        [Tooltip("The bar is put above this controller.")]
        [SerializeField] Vector3 _barPosition = new Vector3(0f, 0.118f, 0.029f);
        [SerializeField] Vector3 _barAngles = new Vector3(50f, 0f, 0f);
        [SerializeField] float _metersPerUnit = 0.0006f;
        [SerializeField] InputAction _toggleAction = new InputAction("Edit", InputActionType.Button,
            "<XRController>{RightHand}/{SecondaryButton}", "hold(duration=1)");

        EditBarView _bar;
        ShelfPanel _shelf;
        ExperienceDocument _document;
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

        void OnDestroy() => _shelf?.Dispose();

        void Update()
        {
            if (_bar == null || !_tools.enabled)
                return;
            _barAnchor.gameObject.SetActive(!_pointer.HasQuestion);
            if (_shelf.IsOpen)
                _shelf.Update();
            // The steps get coarser while the player grows.
            if (_tools.SnapStep != _shownStep)
                RefreshBar();
            if (_tools.HasSelection)
                _bar.ShowSize(_tools.SelectedSize);
        }

        void OnToggle(InputAction.CallbackContext context) => Switch();

        void Switch()
        {
            if (!_session.InHub)
                _session.SetEditing(!_session.Editing);
        }

        void ToggleShelf()
        {
            _shelf.Toggle();
            RefreshBar();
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
            {
                _bar.Root.SetActive(editing);
                if (!editing)
                    _shelf.Close();
                if (_document != _session.Document)
                    _shelf.Restart();
                _document = _session.Document;
            }
            _pointer.SetInUse(this, editing);
            RefreshBar();
        }

        void CreateBar()
        {
            _barAnchor = new GameObject("Edit Bar") { layer = LayerMask.NameToLayer("UI") }.transform;
            PlaceBar();
            _bar = new EditBarView(_barAnchor, _metersPerUnit, _camera, _navigation, _tools, _saver, ToggleShelf, Switch);
            var shelf = new GameObject("Shelf") { layer = _barAnchor.gameObject.layer }.transform;
            shelf.SetParent(_barAnchor, false);
            shelf.localPosition = new Vector3(0f, ((EditBarView.Height + ShelfPanelView.Height) * 0.5f + ShelfGap) * _metersPerUnit, 0f);
            _shelf = new ShelfPanel(shelf, _metersPerUnit, _camera, _loader, _tools);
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
            _bar.ShowSeveral(_tools.SelectsSeveral);
            _bar.ShowShelf(_shelf.IsOpen);
            _bar.ShowUnsaved(document.HasUnsavedChanges);
            _bar.ShowSelection(_tools.SelectedName);
            string hint = !string.IsNullOrEmpty(_tools.Hint) ? _tools.Hint
                : document.UndoLabel != null ? "Last: " + document.UndoLabel : StartHint;
            _bar.ShowSteps(document.UndoLabel != null, document.RedoLabel != null, hint);
        }
    }
}
