using System;
using System.IO;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The bar and the panels beside it, which are open one at a time: everything about the tools that can be read
    // and pressed. There is one set of them wherever the tools can be used.
    public sealed class EditPanels : IDisposable
    {
        const float BudgetInterval = 0.5f;
        const float EyeHeight = 1.6f;

        // Where they are, and what they look like there.
        public struct Place
        {
            public Transform Bar;
            // For a panel of this name and height.
            public Func<string, float, Transform> Panel;
            public float MetersPerUnit;
            public Camera Camera;
            public IPanelPointer Pointer;
            // Null where nobody walks or flies.
            public EditNavigation Travel;
            // While there is nothing else to say.
            public string Hint;
        }

        readonly ExperienceSession _session;
        readonly ExperienceLoader _loader;
        readonly EditTools _tools;
        readonly PromptPanel _prompt;
        readonly EditNavigation _travel;
        readonly string _startHint;
        readonly EditBarView _bar;
        readonly ShelfPanel _shelf;
        readonly PropertyPanel _properties;
        // Instead of the properties while nothing is selected.
        readonly WorldPanel _world;
        readonly RulePanel _rules;
        // A tab of the rules.
        readonly LinkPanel _links;
        readonly ExperienceBudget _budget = new ExperienceBudget();
        ExperienceDocument _measured;
        int _measuredRevision;
        float _nextBudget;
        ExperienceDocument _document;
        float _shownStep;
        bool _shown;

        public EditPanels(ExperienceSession session, ExperienceLoader loader, ExperienceSaver saver, EditTools tools, PromptPanel prompt, in Place place)
        {
            _session = session;
            _loader = loader;
            _tools = tools;
            _prompt = prompt;
            _travel = place.Travel;
            _startHint = place.Hint;
            float size = place.MetersPerUnit;
            Camera camera = place.Camera;
            IPanelPointer pointer = place.Pointer;
            _bar = new EditBarView(place.Bar, size, camera, _travel, tools, saver, Keep, ToggleShelf, ToggleProperties, ToggleRules, SwitchMode);
            _shelf = new ShelfPanel(place.Panel("Shelf", ShelfPanelView.Height), size, camera, loader, tools, prompt);
            _properties = new PropertyPanel(place.Panel("Properties", PropertyPanelView.Height), size, camera, loader, tools, prompt, pointer, ChooseTemplate);
            _world = new WorldPanel(place.Panel("World", PropertyPanelView.Height), size, camera, loader, tools, prompt, pointer);
            _rules = new RulePanel(place.Panel("Rules", PropertyPanelView.Height), size, camera, loader, tools, prompt, pointer, ShowLinks);
            _links = new LinkPanel(place.Panel("Links", PropertyPanelView.Height), size, camera, loader, tools, prompt, pointer, ShowRules);
            _bar.Root.SetActive(false);
        }

        public void Dispose() => _shelf.Dispose();

        // After every change of the session, and when the tools are taken elsewhere.
        public void Show(bool shown)
        {
            if (_shown && !shown)
                ClosePanels();
            _shown = shown;
            _bar.Root.SetActive(shown);
            if (shown && _document != _session.Document)
            {
                ClosePanels();
                _shelf.Restart();
                _document = _session.Document;
            }
            Refresh();
        }

        // Every frame while they are shown.
        public void Update()
        {
            if (_shelf.IsOpen)
                _shelf.Update();
            // The steps get coarser while the player grows.
            if (_tools.SnapStep != _shownStep)
                Refresh();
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
            Vector3 eye = _tools.IsAbove ? document.Data.spawn.position + Vector3.up * EyeHeight : _tools.Eye.position;
            _bar.ShowBudget(_budget, _budget.CountDrawn(eye));
        }

        void SwitchMode() => _session.SetEditing(!_session.Editing);

        public void ToggleShelf()
        {
            bool open = !_shelf.IsOpen || _shelf.IsChoosing;
            ClosePanels();
            if (open)
                _shelf.Open();
            Refresh();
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

        public void ToggleProperties()
        {
            bool open = !_properties.IsOpen && !_world.IsOpen;
            ClosePanels();
            if (open)
                OpenProperties();
            Refresh();
        }

        void OpenProperties()
        {
            if (_tools.HasSubject)
                _properties.Open(_session.Document);
            else
                _world.Open(_session.Document);
        }

        public void ToggleRules()
        {
            bool open = !_rules.IsOpen && !_links.IsOpen;
            ClosePanels();
            if (open)
                _rules.Open(_session.Document);
            Refresh();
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
                Refresh();
            });
            Refresh();
        }

        void ClosePanels()
        {
            _shelf.Close();
            _properties.Close();
            _world.Close();
            _rules.Close();
            _links.Close();
        }

        public void Refresh()
        {
            if (!_shown || !_tools.enabled || _session.Document == null)
                return;
            ExperienceDocument document = _session.Document;
            if (_travel != null)
                _bar.ShowMode(_travel.Mode);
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
                : document.UndoLabel != null ? "Last: " + document.UndoLabel : _startHint;
            _bar.ShowSteps(document.UndoLabel != null, document.RedoLabel != null, hint);
            _properties.Refresh();
            _world.Refresh();
            _rules.Refresh();
            _links.Refresh();
        }
    }
}
