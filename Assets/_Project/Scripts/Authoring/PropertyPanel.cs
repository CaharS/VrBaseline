using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Models;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Shows and changes everything about the selected object that is not done by hand: how it looks, where it is,
    // how heavy it is and what it does. Several objects can be changed at once in what they have in common.
    public sealed class PropertyPanel : FieldPanel
    {
        const string WholeObject = "Whole object";
        const string BehaviourTab = "Behaviours";
        const string Help = "Point at a setting to read what it does";
        const string TurnHelp = "Hold a value and slide to change it, or turn the wrist";
        // Seconds. Objects of many parts take longer to build again, which is too long while the hand moves.
        const double LongestChange = 0.006;

        static readonly string[] s_Tabs = { "Look", "Place", "Physics", BehaviourTab };
        static readonly string[] s_SharedTabs = { "Look", "Physics" };

        // Asks for a template; the answer is null when none was picked.
        readonly Action<string, Action<string>> _chooseTemplate;

        // What is shown was read from here: the path of an object or of one of its parts.
        string _object;
        int _count;
        ObjectData _data;
        // Seen from there, "" for all of it.
        string _part = "";
        string _tab = s_Tabs[0];
        // The key of the open one; null while a tab is shown.
        string _behaviour;
        object _settings;
        List<string> _keys = new List<string>();
        ObjectData _inherited;
        bool _writing;
        bool _isSlow;
        string _slowWhere;
        // What the hand made of a value of a slow object, only shown so far. Null when there is nothing to write.
        Func<object, object> _waiting;
        SettingField _waitingField;

        public PropertyPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools, PromptPanel prompt, IPanelPointer pointer,
            Action<string, Action<string>> chooseTemplate) : base(parent, metersPerUnit, eventCamera, loader, tools, prompt, pointer)
        {
            _chooseTemplate = chooseTemplate;
            Actions.Back = GoBack;
            Actions.PickPart = PickPart;
            Actions.Tab = OnTab;
            Actions.Open = OnOpen;
            Actions.Switch = OnSwitch;
            Actions.Remove = OnRemove;
        }

        bool IsPart => _part.Length > 0 || _object.IndexOf('/') >= 0;
        bool Several => _count > 1;
        protected override string Where => $"{_object}/{_part}:{_behaviour}";
        ObjectData Target => _data.FindPart(_part);
        IReadOnlyList<string> Tabs => Several ? s_SharedTabs : s_Tabs;

        public void Open(ExperienceDocument document)
        {
            Document = document;
            View.Root.SetActive(true);
            Refresh();
            ShowPage();
        }

        public void Close()
        {
            if (View.Root != null)
                View.Root.SetActive(false);
            Tools.Mark();
        }

        // The selection or the document may be different now.
        public void Refresh()
        {
            if (!IsOpen || _writing)
                return;
            IReadOnlyList<string> ids = Tools.SubjectIds;
            string first = ids.Count > 0 ? ids[0] : null;
            bool other = first != _object || ids.Count != _count;
            if (!other && _waiting != null)
                return;
            _object = first;
            _count = ids.Count;
            bool was = !other && StillThere();
            _data = first != null ? Document.Read(first) : null;
            if (!was || !StillThere())
            {
                if (_data == null || Several || Target == null)
                    _part = "";
                _behaviour = null;
                PageNumber = 0;
                Body = Page.Fields;
                ShowPage();
                return;
            }
            Read();
            if (_data != null && (Turning || Body == Page.Fields && HasSameFields()))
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

        protected override void ShowPage()
        {
            Turning = false;
            _waiting = null;
            View.Clear();
            MarkPart(_part);
            if (_data == null)
            {
                View.ShowTitle("Properties", false, null);
                View.ShowEmpty("Select an object to see what can be changed about it.");
                return;
            }
            Read();
            if (Body == Page.Fields && _behaviour == null && _tab == BehaviourTab && !Several)
                Body = Page.List;
            bool onTab = _behaviour == null && Body < Page.Choices;
            View.ShowTitle(Tools.SubjectName, !onTab, onTab && !Several && _data.children.Count > 0 ? "Part: " + NameOfPart(_part) : null);
            if (onTab)
                View.ShowTabs(Tabs, TabIndex);
            View.ShowDescription(Help);
            switch (Body)
            {
                case Page.Fields:
                    ShowSettings();
                    break;
                case Page.List:
                    ShowBehaviours();
                    break;
                case Page.Choices:
                    ShowChoices();
                    break;
                case Page.Colors:
                    ShowColorPage();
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
            if (fields.Count != Fields.Count)
                return false;
            for (int i = 0; i < fields.Count; i++)
            {
                if (fields[i] != Fields[i])
                    return false;
            }
            return true;
        }

        void ShowSettings()
        {
            Fields = FieldsNow();
            if (_behaviour != null)
            {
                View.ShowHeading(NameOfBehaviour(_behaviour), null);
                View.ShowDescription(OpenBehaviour != null ? OpenBehaviour.Description : "");
            }
            if (Fields.Count == 0)
                View.ShowEmpty(_behaviour != null ? "There is nothing to set here."
                    : !IsPart && _data.children.Count > 0 ? "Nothing to change here for the whole object." : "Nothing to change here.");
            ShowRows();
            if (_behaviour == null && Fields.Exists(field => field.Kind == SettingKind.Number))
                View.ShowDescription(TurnHelp);
        }

        protected override object SourceOf(SettingField field) => _behaviour != null ? _settings : ObjectProperties.SourceOf(field, Target, IsPart);

        void ShowBehaviours()
        {
            _inherited = Document.ReadInherited(_part.Length > 0 ? _object + "/" + _part : _object);
            _keys = new List<string>(Target.behaviours.Keys);
            ShowPages(_keys.Count, PropertyPanelView.LinesBesideAdd);
            for (int i = 0; i < PropertyPanelView.LinesBesideAdd && KeyAt(i) is string key; i++)
            {
                BehaviourData data = Target.behaviours[key];
                bool known = BehaviourCatalog.TryGet(data.TypeFor(key), out _);
                bool inherited = _inherited != null && _inherited.behaviours.ContainsKey(key);
                View.ShowLine(i, new LineView.Content
                {
                    Text = NameOfBehaviour(key),
                    CanOpen = known,
                    Button = data.enabled ? "On" : "Off",
                    IsLit = data.enabled,
                    CanRemove = !inherited,
                });
            }
            View.ShowAdd("Add behaviour");
            View.ShowDescription(_keys.Count == 0 ? "It does nothing yet" : "Press one to change its settings");
        }

        string KeyAt(int place)
        {
            int index = PageNumber * PropertyPanelView.LinesBesideAdd + place;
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

        // ---- Getting around

        void GoBack()
        {
            if (Body < Page.Choices)
                _behaviour = null;
            Go(Page.Fields);
        }

        void OnTab(int index)
        {
            _tab = Tabs[index];
            Go(Page.Fields);
        }

        protected override (int Count, int PerPage) ListSize => (_keys.Count, PropertyPanelView.LinesBesideAdd);

        protected override void HoverLine(int place)
        {
            if (KeyAt(place) is string key)
                View.ShowDescription(DescribeBehaviour(key));
        }

        string DescribeBehaviour(string key)
        {
            BehaviourData data = Target.behaviours[key];
            if (!BehaviourCatalog.TryGet(data.TypeFor(key), out BehaviourDefinition definition))
                return "Made with a newer version of the game. It is kept but does nothing here.";
            BehaviourDefinition missing = data.enabled ? ObjectBehaviours.MissingFor(definition, Target) : null;
            return missing != null ? $"Does nothing without {missing.Name}" : definition.Description;
        }

        void MarkPart(string path)
        {
            if (path.Length > 0)
                Tools.Mark($"{_object}/{path}");
            else
                Tools.Mark();
        }

        void PickPart()
        {
            var choices = new List<Choice>();
            void AddPart(string path) => choices.Add(new Choice
            {
                Label = NameOfPart(path),
                IsChosen = () => _part == path,
                Hover = () => MarkPart(path),
                Choose = () =>
                {
                    _part = path;
                    Go(Page.Fields);
                },
            });
            AddPart("");
            foreach (string path in WordList.Parts(_data))
                AddPart(path);
            Ask("Which part?", choices);
        }

        protected override void OnExtra()
        {
            if (Body == Page.List)
                PickBehaviour();
            else
                base.OnExtra();
        }

        // ---- Settings

        protected override void Step(SettingField field, object copy, int direction)
        {
            if (IsOnGrid(field))
                MoveOnGrid(field, copy, direction);
            else
                base.Step(field, copy, direction);
        }

        bool IsOnGrid(SettingField field) => Tools.Snaps && !IsPart && _behaviour == null && field.Name == nameof(ObjectData.position);

        // To the lines objects snap to. Heights are those of the lowest point, which is not known here.
        void MoveOnGrid(SettingField field, object copy, int count)
        {
            float step = Tools.SnapStep;
            var number = (float)field.GetValue(copy);
            field.SetNumber(copy, field.Axis == 1 ? number + count * step : EditSnap.NextLine(number, step, count));
        }

        // ---- Turning a value with the hand

        protected override void OnTurnStarted()
        {
            _isSlow &= Where == _slowWhere;
        }

        protected override bool HasTenths(SettingField field) => !IsOnGrid(field);

        protected override void Turn(SettingField field, object copy, int count, bool tenths, float firstStep)
        {
            if (IsOnGrid(field))
                MoveOnGrid(field, copy, count);
            else
                base.Turn(field, copy, count, tenths, firstStep);
        }

        protected override bool Follow(SettingField field, object value, Func<object, object> change)
        {
            if (!_isSlow || !Turning)
                return base.Follow(field, value, change);
            field.SetValue(SourceOf(field), value);
            _waiting = change;
            _waitingField = field;
            ShowValues();
            return true;
        }

        protected override void OnTurnRests()
        {
            Func<object, object> change = _waiting;
            _waiting = null;
            if (change != null && IsOpen)
                WriteEach(_waitingField, change, true);
        }

        // Which settings there are can depend on the one that was turned.
        protected override void OnTurnEnded()
        {
            if (Body == Page.Fields)
                Refresh();
        }

        protected override bool IsName(SettingField field) => _behaviour == null;

        protected override bool IsFilter(SettingField field) => _behaviour != null;

        protected override void PickTemplate(SettingField field)
        {
            string asked = Where;
            _chooseTemplate(field.Description, id =>
            {
                // Another object may have been selected in the meantime.
                if (id != null && Where == asked)
                    Write(field, id);
            });
        }

        protected override IEnumerable<string> CollectWords(SettingField field)
        {
            if (field.Kind == SettingKind.Template)
                return Templates();
            switch (field.Words)
            {
                case WordKind.Part:
                    return WordList.Parts(Target);
                case WordKind.Material:
                    return Loader.Materials();
                case WordKind.Model:
                    return Models();
                case WordKind.Value:
                    return Document.Data.values.Keys;
                default:
                    return Loader.KnownResources();
            }
        }

        IEnumerable<string> Models()
        {
            Loader.Models.LookSoon();
            foreach (ModelInfo info in Loader.Models.Known)
            {
                if (info.Error == null)
                    yield return info.Id;
            }
        }

        // In the order of the shelf.
        List<string> Templates()
        {
            var ids = new List<string>();
            foreach (ObjectShelf.Section section in Loader.Shelf())
            {
                foreach (ObjectShelf.Item item in section.Items)
                {
                    if (item.Template != null && !ids.Contains(item.Template))
                        ids.Add(item.Template);
                }
            }
            return ids;
        }

        protected override bool HasSource => _data != null;

        // The new value comes from the one each selected object has.
        protected override void WriteEach(SettingField field, Func<object, object> change, bool counts = false)
        {
            bool continues = GoesOn(field, counts);
            BehaviourDefinition definition = _behaviour != null ? OpenBehaviour : null;
            string key = _behaviour;
            Change($"Change {field.Label.ToLowerInvariant()} of", data =>
            {
                if (definition == null)
                {
                    object value = change(field.GetValue(ObjectProperties.SourceOf(field, data, IsPart)));
                    ObjectProperties.Write(data, field, value, IsPart);
                    if (field.Name == nameof(ObjectData.model) && Loader.Models.InfoOf((string)value) is ModelInfo info)
                        ObjectProperties.FitToModel(data, info.PlacedSize);
                }
                else
                    data.behaviours[key].ChangeSettings(definition, settings => field.SetValue(settings, change(field.GetValue(settings))));
            }, continues);
            Remember(field, counts);
        }

        void Change(string label, Action<ObjectData> edit, bool continues = false)
        {
            double started = Time.realtimeSinceStartupAsDouble;
            _writing = true;
            try
            {
                Tools.Edit($"{label} {Tools.SubjectName}", data => edit(data.FindPart(_part)), continues);
            }
            finally
            {
                _writing = false;
            }
            _isSlow = Time.realtimeSinceStartupAsDouble - started > LongestChange;
            _slowWhere = Where;
            Refresh();
        }

        // ---- Behaviours

        void OnOpen(int place)
        {
            _behaviour = KeyAt(place);
            Go(Page.Fields);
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
            Go(Page.Fields);
            TellReplaced(replaced);
        }

        void TellReplaced(List<string> replaced)
        {
            // On the bar, where it stays: the line down here is about whatever the hand points at.
            if (replaced.Count > 0)
                Tools.Say($"{string.Join(" and ", replaced)} is off now: they do not go together");
        }
    }
}
