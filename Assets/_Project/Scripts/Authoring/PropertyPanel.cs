using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Behaviours.Sensors;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Shows and changes everything about the selected object that is not done by hand: how it looks, where it is,
    // how heavy it is and what it does. Several objects can be changed at once in what they have in common.
    public sealed class PropertyPanel : IValueTurner
    {
        enum Page
        {
            // One of the tabs, or a behaviour's settings.
            Settings,
            Behaviours,
            Choices,
            Colors,
        }

        sealed class Choice
        {
            public string Label;
            public string Description = "";
            // Why it cannot be chosen; null when it can.
            public string Problem;
            public Func<bool> IsChosen;
            public Action Choose;
            public Action Hover;
        }

        const string WholeObject = "Whole object";
        const string BehaviourTab = "Behaviours";
        const string Help = "Point at a setting to read what it does";
        const string TurnHelp = "Hold a value and slide the hand or turn the wrist to change it";
        const float LeastOpacity = 0.1f;
        // Seconds. Objects of many parts take longer to build again, which is too long while the hand moves.
        const double LongestChange = 0.006;
        const int LongestWord = 24;
        const int LongestText = 200;

        static readonly string[] s_Tabs = { "Look", "Place", "Physics", BehaviourTab };
        static readonly string[] s_SharedTabs = { "Look", "Physics" };

        readonly PropertyPanelView _view;
        readonly ExperienceLoader _loader;
        readonly EditTools _tools;
        readonly PromptPanel _prompt;
        // Asks for a template; the answer is null when none was picked.
        readonly Action<string, Action<string>> _chooseTemplate;

        ExperienceDocument _document;
        // What is shown was read from here.
        string _object;
        int _count;
        ObjectData _data;
        // "" for the whole object.
        string _part = "";
        string _tab = s_Tabs[0];
        // The key of the open one; null while a tab is shown.
        string _behaviour;
        object _settings;
        List<SettingField> _fields = new List<SettingField>();
        Page _body;
        int _page;
        SettingField _picked;
        List<Choice> _choices;
        string _question;
        string _newWord;
        Action<string> _onNewWord;
        List<string> _keys = new List<string>();
        ObjectData _inherited;
        // The last thing that was changed, and the document right after.
        SettingField _lastField;
        bool _lastCounted;
        string _lastWhere;
        int _lastRevision;
        bool _writing;
        // A value is held and follows the hand. The rows stay where they are meanwhile.
        bool _turning;
        float _turnStep;
        List<string> _turnWords;
        bool _isSlow;
        // What the hand made of a value of a slow object, only shown so far. Null when there is nothing to write.
        Func<object, object> _waiting;
        SettingField _waitingField;

        public PropertyPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools, PromptPanel prompt, PanelPointer pointer,
            Action<string, Action<string>> chooseTemplate)
        {
            _loader = loader;
            _tools = tools;
            _prompt = prompt;
            _chooseTemplate = chooseTemplate;
            _view = new PropertyPanelView(parent, metersPerUnit, eventCamera, pointer, this, new PropertyPanelView.Actions
            {
                Back = GoBack,
                PickPart = PickPart,
                Tab = OnTab,
                Extra = OnExtra,
                Page = OnPage,
                Step = OnStep,
                Value = OnValue,
                Clear = place => Write(FieldAt(place), ""),
                Open = OnOpen,
                Switch = OnSwitch,
                Remove = OnRemove,
                Choose = OnChoose,
                Color = WriteColor,
                Opacity = OnOpacity,
                Hover = OnHover,
            });
            _view.Root.SetActive(false);
        }

        public bool IsOpen => _view.Root != null && _view.Root.activeSelf;

        bool IsPart => _part.Length > 0;
        bool Several => _count > 1;
        string Where => $"{_object}/{_part}:{_behaviour}";
        ObjectData Target => _data.FindPart(_part);
        IReadOnlyList<string> Tabs => Several ? s_SharedTabs : s_Tabs;

        public void Open(ExperienceDocument document)
        {
            _document = document;
            _view.Root.SetActive(true);
            Refresh();
            ShowPage();
        }

        public void Close()
        {
            if (_view.Root != null)
                _view.Root.SetActive(false);
            _tools.MarkPart("");
        }

        // The selection or the document may be different now.
        public void Refresh()
        {
            if (!IsOpen || _writing)
                return;
            IReadOnlyList<string> ids = _tools.SelectedIds;
            string first = ids.Count > 0 ? ids[0] : null;
            bool other = first != _object || ids.Count != _count;
            if (!other && _waiting != null)
                return;
            _object = first;
            _count = ids.Count;
            bool was = !other && StillThere();
            _data = first != null ? _document.Read(first) : null;
            if (!was || !StillThere())
            {
                if (_data == null || Several || Target == null)
                    _part = "";
                _behaviour = null;
                _page = 0;
                _body = Page.Settings;
                ShowPage();
                return;
            }
            Read();
            if (_data != null && (_turning || _body == Page.Settings && HasSameFields()))
                ShowValues();
            else
                ShowPage();
        }

        // Undoing can take away the part or the behaviour that is open.
        bool StillThere() => _data == null || Target != null && (_behaviour == null || Target.behaviours.ContainsKey(_behaviour));

        void Read()
        {
            _settings = _behaviour != null && BehaviourCatalog.TryGet(Target.behaviours[_behaviour].TypeFor(_behaviour), out BehaviourDefinition definition)
                ? Target.behaviours[_behaviour].ReadSettings(definition)
                : null;
        }

        BehaviourDefinition OpenBehaviour =>
            BehaviourCatalog.TryGet(Target.behaviours[_behaviour].TypeFor(_behaviour), out BehaviourDefinition definition) ? definition : null;

        // ---- Showing

        void ShowPage()
        {
            _turning = false;
            _waiting = null;
            _view.Clear();
            _tools.MarkPart(_part);
            if (_data == null)
            {
                _view.ShowTitle("Properties", false, null);
                _view.ShowEmpty("Select an object with the trigger to see what can be changed about it.");
                return;
            }
            Read();
            if (_body == Page.Settings && _behaviour == null && _tab == BehaviourTab && !Several)
                _body = Page.Behaviours;
            bool onTab = _behaviour == null && _body < Page.Choices;
            _view.ShowTitle(_tools.SelectedName, !onTab, onTab && !Several && _data.children.Count > 0 ? "Part: " + NameOfPart(_part) : null);
            if (onTab)
                _view.ShowTabs(Tabs, TabIndex);
            _view.ShowDescription(Help);
            switch (_body)
            {
                case Page.Settings:
                    ShowSettings();
                    break;
                case Page.Behaviours:
                    ShowBehaviours();
                    break;
                case Page.Choices:
                    ShowChoices();
                    break;
                case Page.Colors:
                    _view.ShowHeading(_picked.Label, null);
                    _view.ShowDescription(_picked.Description);
                    ShowColors();
                    break;
            }
        }

        int TabIndex
        {
            get
            {
                for (int i = 0; i < Tabs.Count; i++)
                {
                    if (Tabs[i] == _tab)
                        return i;
                }
                return 0;
            }
        }

        List<SettingField> FieldsNow()
        {
            if (_behaviour == null)
            {
                var group = (ObjectProperties.Group)Array.IndexOf(s_Tabs, Tabs[TabIndex]);
                return ObjectProperties.FieldsOf(group, Target, IsPart, Several);
            }
            var fields = new List<SettingField>();
            if (OpenBehaviour != null)
            {
                foreach (SettingSection section in SettingsSchema.Build(OpenBehaviour.SettingsType))
                    fields.AddRange(section.Fields);
            }
            return fields;
        }

        bool HasSameFields()
        {
            List<SettingField> fields = FieldsNow();
            if (fields.Count != _fields.Count)
                return false;
            for (int i = 0; i < fields.Count; i++)
            {
                if (fields[i] != _fields[i])
                    return false;
            }
            return true;
        }

        void ShowSettings()
        {
            _fields = FieldsNow();
            if (_behaviour != null)
            {
                _view.ShowHeading(NameOfBehaviour(_behaviour), null);
                _view.ShowDescription(OpenBehaviour != null ? OpenBehaviour.Description : "");
            }
            if (_fields.Count == 0)
                _view.ShowEmpty(_behaviour != null ? "There is nothing to set here."
                    : !IsPart && _data.children.Count > 0 ? "Nothing to change here for the whole object." : "Nothing to change here.");
            ShowPages(_fields.Count, PropertyPanelView.RowsPerPage);
            for (int i = 0; i < PropertyPanelView.RowsPerPage && FieldAt(i) is SettingField field; i++)
                _view.ShowRow(i, field, SourceOf(field));
            if (_behaviour == null && _fields.Exists(field => field.Kind == SettingKind.Number))
                _view.ShowDescription(TurnHelp);
        }

        void ShowValues()
        {
            if (_body == Page.Colors)
                ShowColors();
            for (int i = 0; _body == Page.Settings && i < PropertyPanelView.RowsPerPage && FieldAt(i) is SettingField field; i++)
                _view.RefreshRow(i, field, SourceOf(field));
        }

        SettingField FieldAt(int place)
        {
            int index = _page * PropertyPanelView.RowsPerPage + place;
            return index < _fields.Count ? _fields[index] : null;
        }

        object SourceOf(SettingField field) => _behaviour != null ? _settings : ObjectProperties.SourceOf(field, Target, IsPart);

        void ShowBehaviours()
        {
            _inherited = _document.ReadInherited(_object, _part);
            _keys = new List<string>(Target.behaviours.Keys);
            ShowPages(_keys.Count, PropertyPanelView.BehavioursPerPage);
            for (int i = 0; i < PropertyPanelView.BehavioursPerPage && KeyAt(i) is string key; i++)
            {
                BehaviourData data = Target.behaviours[key];
                bool known = BehaviourCatalog.TryGet(data.TypeFor(key), out _);
                bool inherited = _inherited != null && _inherited.behaviours.ContainsKey(key);
                _view.ShowBehaviour(i, NameOfBehaviour(key), known, data.enabled, !inherited);
            }
            _view.ShowAdd();
            _view.ShowDescription(_keys.Count == 0 ? "It does nothing yet" : "Press one to change its settings");
        }

        string KeyAt(int place)
        {
            int index = _page * PropertyPanelView.BehavioursPerPage + place;
            return index < _keys.Count ? _keys[index] : null;
        }

        string NameOfBehaviour(string key)
        {
            string type = Target.behaviours[key].TypeFor(key);
            if (!BehaviourCatalog.TryGet(type, out BehaviourDefinition definition))
                return type;
            return key == type ? definition.Name : $"{definition.Name} ({key})";
        }

        static string NameOfPart(string path) => path.Length == 0 ? WholeObject : path.Replace("/", " / ").Replace('-', ' ');

        void ShowChoices()
        {
            _view.ShowHeading(_question, _newWord);
            ShowPages(_choices.Count, PropertyPanelView.ChoicesPerPage);
            if (_choices.Count == 0)
                _view.ShowEmpty("There is nothing to choose from.");
            for (int i = 0; i < PropertyPanelView.ChoicesPerPage && ChoiceAt(i) is Choice choice; i++)
                _view.ShowChoice(i, choice.Label, choice.IsChosen != null && choice.IsChosen(), choice.Problem == null);
        }

        Choice ChoiceAt(int place)
        {
            int index = _page * PropertyPanelView.ChoicesPerPage + place;
            return index < _choices.Count ? _choices[index] : null;
        }

        void ShowColors() => _view.ShowColors((Color)_picked.GetValue(SourceOf(_picked)), _picked.HasAlpha);

        void ShowPages(int count, int perPage)
        {
            int pages = Mathf.Max(1, (count + perPage - 1) / perPage);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            _view.ShowPages(pages);
        }

        // ---- Getting around

        void Go(Page body)
        {
            _body = body;
            _page = 0;
            ShowPage();
        }

        void GoBack()
        {
            if (_body < Page.Choices)
                _behaviour = null;
            Go(Page.Settings);
        }

        void OnTab(int index)
        {
            _tab = Tabs[index];
            Go(Page.Settings);
        }

        void OnPage(int direction)
        {
            int perPage = _body == Page.Settings ? PropertyPanelView.RowsPerPage
                : _body == Page.Behaviours ? PropertyPanelView.BehavioursPerPage : PropertyPanelView.ChoicesPerPage;
            int count = _body == Page.Settings ? _fields.Count : _body == Page.Behaviours ? _keys.Count : _choices.Count;
            int pages = Mathf.Max(1, (count + perPage - 1) / perPage);
            _page = (_page + direction + pages) % pages;
            ShowPage();
        }

        void OnHover(int place)
        {
            if (_turning)
                return;
            if (_body == Page.Settings && FieldAt(place) is SettingField field)
                _view.ShowDescription(field.Description);
            else if (_body == Page.Behaviours && KeyAt(place) is string key)
                _view.ShowDescription(DescribeBehaviour(key));
            else if (_body == Page.Choices && ChoiceAt(place) is Choice choice)
            {
                _view.ShowDescription(choice.Problem ?? choice.Description);
                choice.Hover?.Invoke();
            }
        }

        string DescribeBehaviour(string key)
        {
            BehaviourData data = Target.behaviours[key];
            if (!BehaviourCatalog.TryGet(data.TypeFor(key), out BehaviourDefinition definition))
                return "Made with a newer version of the game. It is kept but does nothing here.";
            BehaviourDefinition missing = data.enabled ? ObjectBehaviours.MissingFor(definition, Target) : null;
            return missing != null ? $"Does nothing without {missing.Name}" : definition.Description;
        }

        void PickPart()
        {
            var choices = new List<Choice>();
            void AddPart(string path) => choices.Add(new Choice
            {
                Label = NameOfPart(path),
                IsChosen = () => _part == path,
                Hover = () => _tools.MarkPart(path),
                Choose = () =>
                {
                    _part = path;
                    Go(Page.Settings);
                },
            });
            AddPart("");
            foreach (string path in WordList.Parts(_data))
                AddPart(path);
            Ask("Which part?", choices);
        }

        void Ask(string question, List<Choice> choices, string newWord = null, Action<string> onNewWord = null)
        {
            _question = question;
            _choices = choices;
            _newWord = newWord;
            _onNewWord = onNewWord;
            Go(Page.Choices);
        }

        void OnChoose(int place)
        {
            if (ChoiceAt(place) is Choice choice && choice.Problem == null)
                choice.Choose();
        }

        void OnExtra()
        {
            if (_body == Page.Behaviours)
                PickBehaviour();
            else if (_onNewWord != null)
                _prompt.AskForText(_question, "", LongestWord, "Add", _onNewWord);
        }

        // ---- Settings

        void OnStep(int place, int direction)
        {
            if (!(FieldAt(place) is SettingField field))
                return;
            bool onGrid = IsOnGrid(field);
            Write(field, ChangedBy(field, copy =>
            {
                if (!onGrid)
                {
                    field.Change(copy, direction);
                    return;
                }
                MoveOnGrid(field, copy, direction);
            }));
        }

        bool IsOnGrid(SettingField field) => _tools.Snaps && !IsPart && _behaviour == null && field.Name == nameof(ObjectData.position);

        // To the lines objects snap to. Heights are those of the lowest point, which is not known here.
        void MoveOnGrid(SettingField field, object copy, int count)
        {
            float step = _tools.SnapStep;
            var number = (float)field.GetValue(copy);
            field.SetNumber(copy, field.Axis == 1 ? number + count * step : EditSnap.NextLine(number, step, count));
        }

        // ---- Turning a value with the hand

        bool IValueTurner.StartTurn(int place)
        {
            _turning = true;
            _isSlow &= Where == _lastWhere;
            // One step to undo of its own.
            _lastField = null;
            if (place == PropertyPanelView.OpacityPlace)
                return true;
            SettingField field = FieldAt(place);
            _view.ShowDescription(field.Description);
            _turnWords = null;
            if (field.Kind == SettingKind.Number)
                _turnStep = field.StepNow(SourceOf(field));
            else if (field.Kind != SettingKind.Choice)
                _turnWords = field.Kind == SettingKind.Word ? WordsFor(field) : TemplatesFor(field);
            return field.HasTenths && !IsOnGrid(field);
        }

        bool IValueTurner.Turn(int place, int count, bool tenths)
        {
            if (!_turning)
                return false;
            if (count == 0)
            {
                WriteWaiting();
                return false;
            }
            if (place == PropertyPanelView.OpacityPlace)
                return TurnOpacity(count, tenths);
            SettingField field = FieldAt(place);
            object value;
            if (_turnWords != null)
            {
                int index = _turnWords.IndexOf((string)field.GetValue(SourceOf(field)) ?? "");
                value = _turnWords[Mathf.Clamp(index + count, 0, _turnWords.Count - 1)];
            }
            else
            {
                value = ChangedBy(field, copy =>
                {
                    if (IsOnGrid(field))
                        MoveOnGrid(field, copy, count);
                    else
                        field.Turn(copy, count, tenths, _turnStep);
                });
            }
            return Follow(field, value, own => value);
        }

        // The value is what is shown, change what makes it out of the one each selected object has.
        bool Follow(SettingField field, object value, Func<object, object> change)
        {
            object source = SourceOf(field);
            if (Equals(value, field.GetValue(source)))
                return false;
            if (!_isSlow || !_turning)
            {
                WriteEach(field, change, true);
                return true;
            }
            field.SetValue(source, value);
            _waiting = change;
            _waitingField = field;
            ShowValues();
            return true;
        }

        void WriteWaiting()
        {
            Func<object, object> change = _waiting;
            _waiting = null;
            if (change != null && IsOpen)
                WriteEach(_waitingField, change, true);
        }

        // Which settings there are can depend on the one that was turned.
        void IValueTurner.EndTurn()
        {
            if (!_turning)
                return;
            WriteWaiting();
            _turning = false;
            _lastField = null;
            if (_body == Page.Settings)
                Refresh();
        }

        bool TurnOpacity(int count, bool tenths)
        {
            // Files keep it as one of 256 values.
            var color = (Color)_picked.GetValue(SourceOf(_picked));
            float before = Mathf.Round(color.a * 100f) / 100f;
            float alpha = Mathf.Clamp(EditSnap.NextLine(before, tenths ? 0.01f : 0.1f, count), LeastOpacity, 1f);
            return !Mathf.Approximately(alpha, before) && Follow(_picked, WithAlpha(color, alpha), own => WithAlpha((Color)own, alpha));
        }

        // The new value of a field after something was done to a copy.
        object ChangedBy(SettingField field, Action<object> change)
        {
            object source = SourceOf(field);
            object before = field.GetValue(source);
            change(source);
            object after = field.GetValue(source);
            field.SetValue(source, before);
            return after;
        }

        void OnValue(int place)
        {
            if (!(FieldAt(place) is SettingField field))
                return;
            object source = SourceOf(field);
            string text = field.GetValue(source) as string ?? "";
            switch (field.Kind)
            {
                case SettingKind.Toggle:
                case SettingKind.Choice:
                    OnStep(place, 1);
                    break;
                case SettingKind.Number:
                    string limits = field.HasRange ? string.Format(CultureInfo.InvariantCulture, "\n{0} to {1}", field.Min, field.Max) : "";
                    _prompt.AskForNumber(field.Label + limits, field.Format(source), "OK",
                        number => Write(field, ChangedBy(field, copy => field.SetNumber(copy, number))));
                    break;
                case SettingKind.Text:
                    bool isName = _behaviour == null;
                    _prompt.AskForText(field.Label, text, isName ? VrbFile.MaxNameLength : LongestText, "OK", typed => Write(field, typed), isName);
                    break;
                case SettingKind.Color:
                    _picked = field;
                    Go(Page.Colors);
                    break;
                case SettingKind.Tags:
                    PickTags(field);
                    break;
                case SettingKind.Word:
                    PickWord(field, text);
                    break;
                case SettingKind.Template:
                    string asked = Where;
                    _chooseTemplate(field.Description, id =>
                    {
                        // Another object may have been selected in the meantime.
                        if (id != null && Where == asked)
                            Write(field, id);
                    });
                    break;
            }
        }

        // Written on the object, tags are its names. In a behaviour they say what counts, which can also be anything.
        void PickTags(SettingField field)
        {
            bool filters = _behaviour != null;
            var choices = new List<Choice>();
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] Current() => (string[])field.GetValue(SourceOf(field)) ?? Array.Empty<string>();
            bool Has(string[] tags, string tag) => tags != null && Array.Exists(tags, other => string.Equals(other, tag, StringComparison.OrdinalIgnoreCase));
            // Each object keeps the other tags it has.
            void Toggle(string tag)
            {
                bool had = Has(Current(), tag);
                WriteEach(field, own => Has((string[])own, tag) == had ? TagFilter.Toggle((string[])own ?? Array.Empty<string>(), tag) : own);
            }
            void AddTag(string tag, string description = "")
            {
                if (!known.Add(tag))
                    return;
                choices.Add(new Choice
                {
                    Label = tag,
                    Description = description,
                    IsChosen = () => Has(Current(), tag),
                    Choose = () =>
                    {
                        Toggle(tag);
                        ShowPage();
                    },
                });
            }
            if (filters)
            {
                AddTag(TagFilter.AnyTag, "Every object, with or without tags");
                AddTag(Pressable.PlayerTag, "The hands and the body of the player");
            }
            else
            {
                known.Add(TagFilter.AnyTag);
                known.Add(Pressable.PlayerTag);
            }
            foreach (string tag in Current())
                AddTag(tag);
            foreach (string tag in _loader.KnownTags())
                AddTag(tag);
            Ask(field.Label, choices, "New tag", typed =>
            {
                string tag = typed.ToLowerInvariant();
                if (!Has(Current(), tag))
                    Toggle(tag);
                AddTag(tag);
                ShowPage();
            });
        }

        void PickWord(SettingField field, string current)
        {
            var choices = new List<Choice>();
            foreach (string word in WordsFor(field))
            {
                choices.Add(new Choice
                {
                    Label = word.Length == 0 ? "None" : word,
                    Description = field.Description,
                    IsChosen = () => word == current,
                    Choose = () => Pick(word),
                });
            }
            void Pick(string word)
            {
                Write(field, word);
                Go(Page.Settings);
            }
            bool isOpen = field.Words == WordKind.Resource;
            Ask(field.Label, choices, isOpen ? "New kind" : null, isOpen ? typed => Pick(typed.ToLowerInvariant()) : (Action<string>)null);
        }

        // Everything it can be, "" for nothing first.
        List<string> WordsFor(SettingField field)
        {
            var words = new List<string> { "" };
            words.AddRange(field.Words == WordKind.Part ? WordList.Parts(Target) : field.Words == WordKind.Material ? _loader.Materials() : _loader.KnownResources());
            return WithCurrent(words, field);
        }

        // In the order of the shelf.
        List<string> TemplatesFor(SettingField field)
        {
            var ids = new List<string> { "" };
            foreach (ObjectShelf.Section section in _loader.Shelf())
            {
                foreach (ObjectShelf.Item item in section.Items)
                {
                    if (item.Template != null && !ids.Contains(item.Template))
                        ids.Add(item.Template);
                }
            }
            return WithCurrent(ids, field);
        }

        List<string> WithCurrent(List<string> words, SettingField field)
        {
            string current = field.GetValue(SourceOf(field)) as string ?? "";
            if (!words.Contains(current))
                words.Add(current);
            return words;
        }

        void OnOpacity(int direction)
        {
            TurnOpacity(direction, false);
            ShowColors();
        }

        void WriteColor(Color color)
        {
            WriteEach(_picked, own => WithAlpha(color, ((Color)own).a));
            ShowColors();
        }

        static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        void Write(SettingField field, object value)
        {
            if (_data != null && !Equals(value, field.GetValue(SourceOf(field))))
                WriteEach(field, own => value, field.Kind == SettingKind.Number);
        }

        // The new value comes from the one each selected object has. Presses on the same number are one step to undo,
        // and so is a value that follows the hand.
        void WriteEach(SettingField field, Func<object, object> change, bool counts = false)
        {
            bool continues = counts && _lastCounted && field == _lastField && Where == _lastWhere && _document.Revision == _lastRevision;
            BehaviourDefinition definition = _behaviour != null ? OpenBehaviour : null;
            string key = _behaviour;
            Change($"Change {field.Label.ToLowerInvariant()} of", data =>
            {
                if (definition == null)
                    ObjectProperties.Write(data, field, change(field.GetValue(ObjectProperties.SourceOf(field, data, IsPart))), IsPart);
                else
                    data.behaviours[key].ChangeSettings(definition, settings => field.SetValue(settings, change(field.GetValue(settings))));
            }, continues);
            _lastCounted = counts;
            _lastField = field;
            _lastWhere = Where;
            _lastRevision = _document.Revision;
        }

        void Change(string label, Action<ObjectData> edit, bool continues = false)
        {
            double started = Time.realtimeSinceStartupAsDouble;
            _writing = true;
            try
            {
                _tools.Edit($"{label} {_tools.SelectedName}", data => edit(data.FindPart(_part)), continues);
            }
            finally
            {
                _writing = false;
            }
            _isSlow = Time.realtimeSinceStartupAsDouble - started > LongestChange;
            Refresh();
        }

        // ---- Behaviours

        void OnOpen(int place)
        {
            _behaviour = KeyAt(place);
            Go(Page.Settings);
        }

        void OnSwitch(int place)
        {
            string key = KeyAt(place);
            bool on = !Target.behaviours[key].enabled;
            BehaviourCatalog.TryGet(Target.behaviours[key].TypeFor(key), out BehaviourDefinition definition);
            var replaced = new List<string>();
            Change($"Switch {(on ? "on" : "off")} {NameOfBehaviour(key).ToLowerInvariant()} of", data =>
            {
                if (on && definition != null)
                    replaced = ObjectBehaviours.SwitchOn(data, key, definition);
                else
                    data.behaviours[key].enabled = on;
            });
            TellReplaced(replaced);
        }

        void OnRemove(int place)
        {
            string key = KeyAt(place);
            Change($"Remove {NameOfBehaviour(key).ToLowerInvariant()} from", data => data.behaviours.Remove(key));
        }

        void PickBehaviour()
        {
            var present = new HashSet<string>();
            foreach (KeyValuePair<string, BehaviourData> entry in Target.behaviours)
                present.Add(entry.Value.TypeFor(entry.Key));
            var definitions = new List<BehaviourDefinition>(BehaviourCatalog.All);
            definitions.RemoveAll(definition => present.Contains(definition.Id));
            definitions.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            var choices = new List<Choice>();
            foreach (BehaviourDefinition definition in definitions)
            {
                choices.Add(new Choice
                {
                    Label = definition.Name,
                    Description = definition.Description,
                    Problem = ObjectBehaviours.WhyNot(definition, Target, IsPart),
                    Choose = () => AddBehaviour(definition),
                });
            }
            Ask("What should it do?", choices);
        }

        void AddBehaviour(BehaviourDefinition definition)
        {
            var replaced = new List<string>();
            Change($"Add {definition.Name.ToLowerInvariant()} to", data => replaced = ObjectBehaviours.Add(data, definition));
            // Its settings come next, when it has any.
            _behaviour = SettingsSchema.Build(definition.SettingsType).Count > 0 ? definition.Id : null;
            Go(Page.Settings);
            TellReplaced(replaced);
        }

        void TellReplaced(List<string> replaced)
        {
            // On the bar, where it stays: the line down here is about whatever the hand points at.
            if (replaced.Count > 0)
                _tools.Say($"{string.Join(" and ", replaced)} is off now: they do not go together");
        }
    }
}
