using System;
using System.IO;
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
        const float PanelGap = 12f;
        const float BudgetInterval = 0.5f;
        const float EyeHeight = 1.6f;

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

        EditBarView _bar;
        // The panels above the bar, one at a time.
        ShelfPanel _shelf;
        PropertyPanel _properties;
        // Instead of the properties while nothing is selected.
        WorldPanel _world;
        RulePanel _rules;
        // A tab of the rules.
        LinkPanel _links;
        readonly ExperienceBudget _budget = new ExperienceBudget();
        ExperienceDocument _measured;
        int _measuredRevision;
        float _nextBudget;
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
            if (Time.unscaledTime >= _nextBudget)
                CountBudget();
        }

        void CountBudget()
        {
            _nextBudget = Time.unscaledTime + BudgetInterval;
            ExperienceDocument document = _session.Document;
            if (document != _measured || document.Revision != _measuredRevision)
            {
                _measured = document;
                _measuredRevision = document.Revision;
                _budget.Measure(_loader.Objects);
            }
            // Over the model nobody will ever stand. What counts there is the start.
            Vector3 eye = _navigation.Mode == TravelMode.Miniature ? document.Data.spawn.position + Vector3.up * EyeHeight : _camera.transform.position;
            _bar.ShowBudget(_budget, _budget.CountDrawn(eye));
        }

        void OnToggle(InputAction.CallbackContext context) => Switch();

        void Switch()
        {
            if (!_session.InHub)
                _session.SetEditing(!_session.Editing);
        }

        void ToggleShelf()
        {
            bool open = !_shelf.IsOpen || _shelf.IsChoosing;
            ClosePanels();
            if (open)
                _shelf.Open();
            RefreshBar();
        }

        // For every experience, on a shelf of the player's own.
        void Keep()
        {
            _tools.Finish();
            if (!_tools.CanKeep)
                return;
            ObjectData data = _session.Document.ReadAlone(_tools.SubjectIds[0]);
            _prompt.AskForText("Its name on your shelf", _tools.SubjectName, VrbFile.MaxNameLength, "Keep", name =>
            {
                try
                {
                    _loader.Keep(name, data);
                }
                catch (Exception exception) when (exception is InvalidOperationException || exception is IOException || exception is UnauthorizedAccessException)
                {
                    _tools.Say("Could not be kept: " + exception.Message);
                    return;
                }
                ClosePanels();
                _shelf.OpenMine();
                _tools.Say(name + " is under Add in every experience now");
            });
        }

        void ToggleProperties()
        {
            bool open = !_properties.IsOpen && !_world.IsOpen;
            ClosePanels();
            if (open)
                OpenProperties();
            RefreshBar();
        }

        void OpenProperties()
        {
            if (_tools.HasSubject)
                _properties.Open(_session.Document);
            else
                _world.Open(_session.Document);
        }

        void ToggleRules()
        {
            bool open = !_rules.IsOpen && !_links.IsOpen;
            ClosePanels();
            if (open)
                _rules.Open(_session.Document);
            RefreshBar();
        }

        // from, to: of a new one, or null.
        void ShowLinks(string from, string to)
        {
            ClosePanels();
            _links.Open(_session.Document);
            if (from != null)
                _links.Connect(from, to);
        }

        void ShowRules(int tab)
        {
            ClosePanels();
            _rules.Open(_session.Document, tab);
        }

        // The shelf takes the place of the properties until something is picked.
        void ChooseTemplate(string question, Action<string> onChosen)
        {
            ClosePanels();
            _shelf.Choose(question, template =>
            {
                ClosePanels();
                _properties.Open(_session.Document);
                onChosen(template);
                RefreshBar();
            });
            RefreshBar();
        }

        void ClosePanels()
        {
            _shelf.Close();
            _properties.Close();
            _world.Close();
            _rules.Close();
            _links.Close();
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
                    ClosePanels();
                if (_document != _session.Document)
                {
                    ClosePanels();
                    _shelf.Restart();
                }
                _document = _session.Document;
            }
            _pointer.SetInUse(this, editing);
            RefreshBar();
        }

        void CreateBar()
        {
            _barAnchor = new GameObject("Edit Bar") { layer = LayerMask.NameToLayer("UI") }.transform;
            PlaceBar();
            _bar = new EditBarView(_barAnchor, _metersPerUnit, _camera, _navigation, _tools, _saver, Keep, ToggleShelf, ToggleProperties, ToggleRules, Switch);
            _shelf = new ShelfPanel(PlaceAbove("Shelf", ShelfPanelView.Height), _metersPerUnit, _camera, _loader, _tools, _prompt);
            _properties = new PropertyPanel(PlaceAbove("Properties", PropertyPanelView.Height), _metersPerUnit, _camera, _loader, _tools, _prompt, _pointer, ChooseTemplate);
            _world = new WorldPanel(PlaceAbove("World", PropertyPanelView.Height), _metersPerUnit, _camera, _loader, _tools, _prompt, _pointer);
            _rules = new RulePanel(PlaceAbove("Rules", PropertyPanelView.Height), _metersPerUnit, _camera, _loader, _tools, _prompt, _pointer, ShowLinks);
            _links = new LinkPanel(PlaceAbove("Links", PropertyPanelView.Height), _metersPerUnit, _camera, _loader, _tools, _prompt, _pointer, ShowRules);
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
            _bar.ShowShelf(_shelf.IsOpen && !_shelf.IsChoosing);
            if (_properties.IsOpen && !_tools.HasSubject || _world.IsOpen && _tools.HasSubject)
            {
                ClosePanels();
                OpenProperties();
            }
            _bar.ShowProperties(_properties.IsOpen || _world.IsOpen || _shelf.IsChoosing);
            _bar.ShowRules(_rules.IsOpen || _links.IsOpen);
            _bar.ShowUnsaved(document.HasUnsavedChanges);
            _bar.ShowSelection(_tools.SubjectName, _tools.HasSelection, _tools.Inside.Length > 0);
            _bar.ShowJoining(_tools.CanJoin, _tools.CanSplit, _tools.CanOpen, _tools.CanKeep);
            string hint = !string.IsNullOrEmpty(_tools.Hint) ? _tools.Hint
                : document.UndoLabel != null ? "Last: " + document.UndoLabel : StartHint;
            _bar.ShowSteps(document.UndoLabel != null, document.RedoLabel != null, hint);
            _properties.Refresh();
            _world.Refresh();
            _rules.Refresh();
            _links.Refresh();
        }
    }
}
