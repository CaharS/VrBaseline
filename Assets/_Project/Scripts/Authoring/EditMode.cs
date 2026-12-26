using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Switches between playing and editing the open experience, and brings the tools out while editing: in the
    // headset the panels are above one controller.
    public class EditMode : MonoBehaviour
    {
        const string StartHint = "Trigger selects and pulls handles, grip carries";
        const float PanelGap = 12f;

        [SerializeField] ExperienceSession _session;
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] ExperienceSaver _saver;
        [SerializeField] EditNavigation _navigation;
        [SerializeField] EditTools _tools;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] PromptPanel _prompt;
        [SerializeField] Camera _camera;
        [Tooltip("The bar is put above this controller.")]
        [SerializeField] Vector3 _barPosition = new Vector3(0f, 0.123f, 0.035f);
        [SerializeField] Vector3 _barAngles = new Vector3(50f, 0f, 0f);
        [SerializeField] float _metersPerUnit = 0.0006f;
        [SerializeField] InputAction _toggleAction = new InputAction("Edit", InputActionType.Button,
            "<XRController>{RightHand}/{SecondaryButton}", "hold(duration=1)");

        EditPanels _panels;
        Transform _barAnchor;
        bool _shown;

        void OnEnable()
        {
            _session.Changed += OnSessionChanged;
            _navigation.Changed += Refresh;
            _tools.Changed += Refresh;
            _pointer.HandChanged += PlaceBar;
            _toggleAction.performed += OnToggle;
            _toggleAction.Enable();
        }

        void OnDisable()
        {
            _session.Changed -= OnSessionChanged;
            _navigation.Changed -= Refresh;
            _tools.Changed -= Refresh;
            _pointer.HandChanged -= PlaceBar;
            _toggleAction.performed -= OnToggle;
            _toggleAction.Disable();
        }

        void OnDestroy() => _panels?.Dispose();

        void Update()
        {
            if (!_shown || !_tools.enabled)
                return;
            _barAnchor.gameObject.SetActive(!_pointer.HasQuestion);
            _panels.Update();
        }

        // While someone edits at the monitor it brings the tools into the headset.
        void OnToggle(InputAction.CallbackContext context)
        {
            bool elsewhere = _tools.IsElsewhere;
            _tools.Use(null, null);
            if (!_session.InHub && !(elsewhere && _session.Editing))
                _session.SetEditing(!_session.Editing);
        }

        void OnSessionChanged()
        {
            bool editing = _session.Editing;
            if (editing && _tools.enabled)
                _tools.Restart();
            _navigation.enabled = editing;
            _tools.enabled = editing;
            Show();
        }

        void Refresh()
        {
            if (_shown != (_session.Editing && !_tools.IsElsewhere))
                Show();
            else if (_shown)
                _panels.Refresh();
        }

        void Show()
        {
            _shown = _session.Editing && !_tools.IsElsewhere;
            if (_shown && _panels == null)
                CreatePanels();
            _panels?.Show(_shown);
            _pointer.SetInUse(this, _shown);
        }

        void CreatePanels()
        {
            _barAnchor = new GameObject("Edit Bar") { layer = LayerMask.NameToLayer("UI") }.transform;
            PlaceBar();
            _panels = new EditPanels(_session, _loader, _saver, _tools, _prompt, new EditPanels.Place
            {
                Bar = _barAnchor,
                Panel = PlaceAbove,
                MetersPerUnit = _metersPerUnit,
                Camera = _camera,
                Pointer = _pointer,
                Travel = _navigation,
                Hint = StartHint,
            });
        }

        Transform PlaceAbove(string name, float height)
        {
            var panel = new GameObject(name) { layer = _barAnchor.gameObject.layer }.transform;
            panel.SetParent(_barAnchor, false);
            panel.localPosition = new Vector3(0f, ((EditBarView.Height + height) * 0.5f + PanelGap) * _metersPerUnit, 0f);
            return panel;
        }

        // The same place above either controller.
        void PlaceBar()
        {
            if (_barAnchor == null)
                return;
            _barAnchor.SetParent(_pointer.PanelHand, false);
            _barAnchor.SetLocalPositionAndRotation(_barPosition, Quaternion.Euler(_barAngles));
        }
    }
}
