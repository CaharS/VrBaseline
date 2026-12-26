using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Sensors;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Where rules are made: a list of them, a card for each one that reads from top to bottom, and a page for each line
    // of a card. Objects are chosen by pointing at them.
    public sealed class RulePanel : FieldPanel
    {
        enum Tab
        {
            Selected,
            All,
            Numbers,
        }

        enum Section
        {
            When,
            If,
            Do,
        }

        const string PointAt = "Point at an object, or choose";
        const string PointHelp = "Point at any object and press the trigger to choose it";
        const int LongestName = 40;
        // Metres an area reaches beyond the object that gets it.
        const float AreaMargin = 0.1f;

        static readonly string[] s_Tabs = { "Selected", "All rules", "Numbers" };

        readonly RuleText _text;
        readonly RuleCables _cables;
        // Everything rules have asked about since the document was last changed.
        readonly Dictionary<string, ObjectData> _read = new Dictionary<string, ObjectData>();
        ExperienceDocument _readFrom;
        int _readRevision;
        Tab _tab;
        // Addresses of rules, or the names of numbers.
        List<string> _listed = new List<string>();
        // The open rule; null while the list is shown.
        string _address;
        RuleData _rule;
        // Its open line, which is a new one below 0.
        Section _section;
        int _index = -1;
        // Of the card, with -1 for what stands above the lines of a section.
        readonly List<(Section Section, int Index)> _lines = new List<(Section, int)>();
        // Of the open line: what it is about, and what opens another choice of it.
        readonly List<(string Text, string Help, Action Open)> _subjects = new List<(string, string, Action)>();
        // Where a page of choices came from; null for the page before.
        Action _back;
        // Where a new cable was plugged in: the rule goes on with that after what sets it off.
        string _plugged;
        int _shownRevision;
        string _shownSelection = "";
        bool _writing;

        public RulePanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools, PromptPanel prompt, PanelPointer pointer)
            : base(parent, metersPerUnit, eventCamera, loader, tools, prompt, pointer)
        {
            _text = new RuleText(Find, id => Document.NameOf(id));
            _cables = new RuleCables { Pressed = OpenRule, Connected = Connect };
            Actions.Back = GoBack;
            Actions.PickPart = AskName;
            Actions.Tab = OnTab;
            Actions.Open = OnOpen;
            Actions.Switch = OnSwitch;
            Actions.Remove = OnRemove;
        }

        // Something is on the page that belongs to a line of the open rule.
        protected override bool HasSource => _rule != null && _index >= 0 && _index < LinesOf(_rule, _section).Length;

        protected override string Where => $"{_address} {_section} {_index}";

        protected override int LinesAbove => _subjects.Count;

        RuleStep OpenStep => LinesOf(_rule, _section)[_index];

        // The path of the object that brings the open rule along; "" when the experience keeps it.
        string Owner => _address == null ? "" : _address.Substring(0, _address.LastIndexOf(':'));

        bool IsOwned => Owner.Length > 0;

        public void Open(ExperienceDocument document)
        {
            Document = document;
            _tab = Tools.HasSubject || document.Data.rules.Count == 0 ? Tab.Selected : Tab.All;
            View.Root.SetActive(true);
            Tools.ShowCables(_cables);
            CloseRule();
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            View.Root.SetActive(false);
            Tools.ShowCables(null);
            _cables.Clear();
            Tools.StopPicking();
            Tools.Mark();
        }

        // The selection or the document may be different now.
        public void Refresh()
        {
            if (!IsOpen || _writing)
                return;
            if (Document.Revision == _shownRevision && Selection == _shownSelection)
                return;
            if (_address != null)
            {
                _rule = Document.ReadRule(_address);
                if (_rule == null)
                {
                    CloseRule();
                    return;
                }
                // Undone together with the page that was about it.
                if (Body == Page.Fields && !HasSource)
                {
                    CloseLine();
                    return;
                }
                if (Turning || Body == Page.Fields && HasSameFields())
                {
                    RememberShown();
                    if (Body == Page.Fields)
                        View.ShowHeading(_text.Say(_address, OpenStep), null);
                    ShowValues();
                    return;
                }
            }
            ShowPage();
        }

        // ---- Showing

        protected override void ShowPage()
        {
            Turning = false;
            RememberShown();
            if (Body != Page.Choices)
            {
                _back = null;
                _plugged = null;
                Tools.StopPicking();
            }
            if (Body != Page.Fields)
                _subjects.Clear();
            View.Clear();
            Tools.Mark();
            switch (Body)
            {
                case Page.List when _address == null:
                    ShowList();
                    break;
                case Page.List:
                    ShowCard();
                    break;
                case Page.Fields:
                    ShowLine();
                    break;
                case Page.Choices:
                    View.ShowTitle(NameOf(_section), true, null);
                    ShowChoices();
                    break;
                case Page.Colors:
                    View.ShowTitle(NameOf(_section), true, null);
                    ShowColorPage();
                    break;
            }
        }

        string Selection => string.Join(" ", Tools.SubjectRoots);

        void RememberShown()
        {
            _shownRevision = Document.Revision;
            _shownSelection = Selection;
            IReadOnlyList<string> ids = Tools.SubjectRoots;
            _cables.Show(Document.Data.rules, Loader.RuleProblems, new HashSet<string>(ids), _address, ids.Count == 1 ? ids[0] : null);
        }

        static string NameOf(Section section) => section == Section.When ? "When" : section == Section.If ? "If" : "Do";

        void ShowList()
        {
            View.ShowTitle("Rules", false, null);
            View.ShowTabs(s_Tabs, (int)_tab);
            _listed = _tab == Tab.Numbers ? new List<string>(Document.Data.values.Keys) : RulesOf(_tab == Tab.All);
            ShowPages(_listed.Count, PropertyPanelView.LinesBesideAdd);
            for (int i = 0; i < PropertyPanelView.LinesBesideAdd && ListedAt(i) is string listed; i++)
                View.ShowLine(i, _tab == Tab.Numbers ? ContentOfNumber(listed) : ContentOfRule(listed));
            View.ShowAdd(_tab == Tab.Numbers ? NewValue : "New rule");
            if (_listed.Count == 0)
                View.ShowEmpty(_tab == Tab.Numbers ? "Numbers are for keeping score, counting and measuring time. A sign can show one."
                    : _tab == Tab.All ? "There are no rules yet. One says: when this happens, do that."
                    : Tools.HasSubject ? "There is no rule about it yet. One says: when this happens, do that." : "Select an object to see the rules about it.");
            else
                View.ShowDescription(_tab == Tab.Numbers ? "Press one to change what it starts at" : "Press one to change it");
        }

        // What an object brings along is only listed with it, unless something is wrong with it.
        List<string> RulesOf(bool all)
        {
            var addresses = new List<string>();
            var ids = new HashSet<string>(Tools.SubjectRoots);
            foreach (KeyValuePair<string, RuleData> entry in Document.Data.rules)
            {
                if (all || RuleEdits.IsAbout(entry.Value, ids))
                    addresses.Add(":" + entry.Key);
            }
            if (all)
            {
                foreach (string address in Loader.RuleProblems.Keys)
                {
                    if (!addresses.Contains(address) && Look(address) != null)
                        addresses.Add(address);
                }
                return addresses;
            }
            foreach (string id in Tools.SubjectRoots)
            {
                ObjectData data = Find(id);
                AddOwn(id, data, addresses);
                foreach (string part in WordList.Parts(data))
                    AddOwn(id + "/" + part, data.FindPart(part), addresses);
            }
            return addresses;
        }

        static void AddOwn(string owner, ObjectData data, List<string> addresses)
        {
            foreach (string key in data.rules.Keys)
                addresses.Add(owner + ":" + key);
        }

        string ListedAt(int place)
        {
            int index = PageNumber * PropertyPanelView.LinesBesideAdd + place;
            return index < _listed.Count ? _listed[index] : null;
        }

        LineView.Content ContentOfNumber(string name) => new LineView.Content
        {
            Text = name,
            Detail = "starts at " + Document.Data.values[name].start.ToString("0.###", CultureInfo.InvariantCulture),
            CanOpen = true,
            CanRemove = true,
        };

        LineView.Content ContentOfRule(string address)
        {
            RuleData rule = Look(address);
            string when = _text.When(address, rule);
            string rest = Rest(address, rule);
            return new LineView.Content
            {
                Text = rule.name.Length > 0 ? rule.name : when,
                Detail = rule.name.Length > 0 ? $"{when}: {rest}" : rest,
                CanOpen = true,
                Button = rule.enabled ? "On" : "Off",
                IsLit = rule.enabled,
                CanRemove = CanRemove(address),
                IsBroken = Loader.RuleProblems.ContainsKey(address),
            };
        }

        string Rest(string address, RuleData rule)
        {
            string condition = _text.If(address, rule);
            return condition.Length > 0 ? $"{condition}: {_text.Do(address, rule)}" : _text.Do(address, rule);
        }

        // What a template brings along can only be switched off.
        bool CanRemove(string address)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            return id.Length == 0 || Document.ReadInherited(part.Length > 0 ? id + "/" + part : id) is not ObjectData inherited || !inherited.rules.ContainsKey(key);
        }

        void ShowCard()
        {
            View.ShowTitle(_rule.name.Length > 0 ? _rule.name : "Rule", true, "Name it");
            View.ShowHeading(Loader.RuleProblems.TryGetValue(_address, out string problem) ? "Stopped: " + problem
                : IsOwned ? "Comes with " + _text.NameOf(_address, "") : "", "Copy");
            _lines.Clear();
            for (Section section = Section.When; section <= Section.Do; section++)
            {
                _lines.Add((section, -1));
                for (int i = 0; i < LinesOf(_rule, section).Length; i++)
                    _lines.Add((section, i));
            }
            ShowPages(_lines.Count, PropertyPanelView.RowsPerPage);
            for (int i = 0; i < PropertyPanelView.RowsPerPage && TryGetLine(i, out Section section, out int index); i++)
                View.ShowLine(i, index < 0 ? HeadingOf(section) : ContentOf(section, index));
            View.ShowDescription(problem ?? "Press a line to change it");
            MarkAll(_rule.Steps);
        }

        // Of the card. index is -1 for what stands above a section.
        bool TryGetLine(int place, out Section section, out int index)
        {
            int line = PageNumber * PropertyPanelView.RowsPerPage + place;
            (section, index) = line < _lines.Count ? _lines[line] : default;
            return line < _lines.Count;
        }

        LineView.Content HeadingOf(Section section)
        {
            int count = LinesOf(_rule, section).Length;
            return new LineView.Content
            {
                Text = section == Section.When ? count > 1 ? "When one of these happens" : "When"
                    : section == Section.If ? count == 0 ? "If (always)" : count == 1 ? "If" : _rule.any ? "If one of these is true" : "If all of these are true"
                    : count < 2 ? "Do" : _rule.random ? "Do one of these by chance" : "Do all of this in order",
                CanOpen = section != Section.When && count > 1,
                Button = "Add",
                IsHeading = true,
            };
        }

        LineView.Content ContentOf(Section section, int index) => new LineView.Content
        {
            Text = _text.Say(_address, LinesOf(_rule, section)[index]),
            CanOpen = true,
            Button = section == Section.Do && index > 0 ? "Up" : null,
            CanRemove = true,
        };

        void ShowLine()
        {
            RuleStep step = OpenStep;
            View.ShowTitle(NameOf(_section), true, null);
            View.ShowHeading(_text.Say(_address, step), null);
            CollectSubjects(step);
            for (int i = 0; i < _subjects.Count; i++)
                View.ShowLine(i, new LineView.Content { Text = _subjects[i].Text, CanOpen = true });
            Fields = FieldsOf(step);
            ShowRows();
            View.ShowDescription("Press a line to choose something else");
            MarkAll(new[] { step });
        }

        List<SettingField> FieldsOf(RuleStep step) => RuleFields.Of(step, _text.Brings(_address, step), _text.IsSwitch(_address, step));

        bool HasSameFields()
        {
            List<SettingField> fields = FieldsOf(OpenStep);
            if (fields.Count != Fields.Count)
                return false;
            for (int i = 0; i < fields.Count; i++)
            {
                if (fields[i] != Fields[i])
                    return false;
            }
            return true;
        }

        void CollectSubjects(RuleStep step)
        {
            _subjects.Clear();
            void Add(string text, string help, Action open) => _subjects.Add((text, help, open));
            if (RuleEdits.HasTarget(step))
            {
                Add(_text.NameOf(_address, step.target), "Choose something else that it is about", AskSubject);
                Add(_text.What(_address, step), "Choose something else about the same object", () => AskWhat(FullPath(step.target)));
                if (step is ActionData move && move.kind == ActionKind.Move)
                    Add(move.to.Length > 0 || IsOwned ? _text.NameOf(_address, move.to) : "No place yet", "Choose another place", () => AskPlace(step));
            }
            else if (step.value.Length > 0)
            {
                Add(step.value, "Choose another number or an object", AskSubject);
                if (step is TriggerData trigger)
                    Add(trigger.kind == TriggerKind.Change ? "changes" : "gets to...", "Choose what has to happen to it", () => AskWhen(step.value));
            }
            else
            {
                Add(NameOf(step), "Choose something else", AskSubject);
            }
        }

        // Of one that is not about an object or a number of the game.
        static string NameOf(RuleStep step)
        {
            switch (step)
            {
                case TriggerData trigger:
                    return trigger.kind == TriggerKind.Every ? "Every few seconds" : "The game starts";
                case ActionData action:
                    return action.kind == ActionKind.Wait ? "Wait" : action.kind == ActionKind.Finish ? "The game ends" : RuleText.Verb(action.kind);
                default:
                    return "By chance";
            }
        }

        protected override object SourceOf(SettingField field) => OpenStep;

        protected override void HoverLine(int place)
        {
            if (Body == Page.Fields)
            {
                if (PageNumber == 0 && place < _subjects.Count)
                    View.ShowDescription(_subjects[place].Help);
            }
            else if (_address != null)
            {
                if (TryGetLine(place, out Section section, out int index))
                    HoverCard(section, index);
            }
            else if (ListedAt(place) is string listed)
            {
                if (_tab == Tab.Numbers)
                {
                    int uses = CountUses(listed);
                    View.ShowDescription(uses == 0 ? "No rule uses it yet" : uses == 1 ? "One rule uses it" : uses + " rules use it");
                    return;
                }
                RuleData rule = Look(listed);
                View.ShowDescription(Loader.RuleProblems.TryGetValue(listed, out string problem) ? "Stopped: " + problem
                    : $"{_text.When(listed, rule)}: {Rest(listed, rule)}");
                MarkAll(rule.Steps, listed);
            }
        }

        void HoverCard(Section section, int index)
        {
            if (index >= 0)
            {
                RuleStep step = LinesOf(_rule, section)[index];
                View.ShowDescription(_text.Say(_address, step));
                MarkAll(new[] { step });
                return;
            }
            View.ShowDescription(section == Section.When ? "What sets the rule off"
                : section == Section.If ? "What has to be true at that moment. Press to choose between all and one of them"
                : "What happens then. Press to choose between all of them and one by chance");
            MarkAll(_rule.Steps);
        }

        int CountUses(string name)
        {
            int uses = 0;
            foreach (RuleData rule in Document.Data.rules.Values)
            {
                foreach (RuleStep step in rule.Steps)
                {
                    if (step.value != name && (step as ConditionData)?.than != name && (step as ActionData)?.from != name)
                        continue;
                    uses++;
                    break;
                }
            }
            return uses;
        }

        void MarkAll(IEnumerable<RuleStep> steps, string address = null)
        {
            var paths = new List<string>();
            foreach (RuleStep step in steps)
            {
                if (RuleEdits.HasTarget(step) && (step.target.Length == 0 || RuleTargets.IsObject(step.target)))
                    paths.Add(RuleText.FullPath(address ?? _address, step.target));
                if (step is ActionData action && action.kind == ActionKind.Move)
                    paths.Add(RuleText.FullPath(address ?? _address, action.to));
            }
            Tools.Mark(paths.ToArray());
        }

        // ---- Getting around

        void GoBack()
        {
            if (Body == Page.Choices)
            {
                Action back = _back;
                _back = null;
                Tools.StopPicking();
                if (back != null)
                    back();
                else
                    Go(HasSource ? Page.Fields : Page.List);
            }
            else if (Body == Page.Colors)
            {
                Go(Page.Fields);
            }
            else if (Body == Page.Fields)
            {
                CloseLine();
            }
            else
            {
                CloseRule();
            }
        }

        void OpenRule(string address)
        {
            _address = address;
            _rule = Document.ReadRule(address);
            CloseLine();
        }

        void CloseRule()
        {
            // A new one can be about anything but what is selected.
            if (_address != null && _tab == Tab.Selected && Look(_address) != null && !RulesOf(false).Contains(_address))
                _tab = Tab.All;
            _address = null;
            _rule = null;
            CloseLine();
        }

        void CloseLine()
        {
            _index = -1;
            Go(Page.List);
        }

        void OnTab(int index)
        {
            _tab = (Tab)index;
            Go(Page.List);
        }

        protected override (int Count, int PerPage) ListSize => _address != null
            ? (_lines.Count, PropertyPanelView.RowsPerPage)
            : (_listed.Count, PropertyPanelView.LinesBesideAdd);

        protected override void OnExtra()
        {
            if (Body != Page.List)
                base.OnExtra();
            else if (_address != null)
                Copy();
            else if (_tab == Tab.Numbers)
                Prompt.AskForText("What should the number be called?", "", LongestWord, "Add", name => Edit("Add " + name.ToLowerInvariant(), () => AddValue(name.ToLowerInvariant())));
            else
                AskNew(Section.When);
        }

        void OnOpen(int place)
        {
            if (Body == Page.Fields)
            {
                _subjects[place].Open();
            }
            else if (_address != null)
            {
                TryGetLine(place, out Section section, out int index);
                if (index < 0)
                {
                    Edit("Change rule", () => Document.ChangeRule(_address, "Change rule", rule =>
                    {
                        if (section == Section.If)
                            rule.any = !rule.any;
                        else
                            rule.random = !rule.random;
                    }));
                    return;
                }
                _section = section;
                _index = index;
                Go(Page.Fields);
            }
            else if (_tab == Tab.Numbers)
            {
                string name = ListedAt(place);
                Prompt.AskForNumber($"What does {name} start at?", Document.Data.values[name].start.ToString("0.###", CultureInfo.InvariantCulture), "OK",
                    number => Edit("Change " + name, () => Document.SetValue(name, (float)number)));
            }
            else
            {
                OpenRule(ListedAt(place));
            }
        }

        void OnSwitch(int place)
        {
            if (_address == null)
            {
                string address = ListedAt(place);
                bool on = !Look(address).enabled;
                string label = on ? "Switch on rule" : "Switch off rule";
                Edit(label, () => Document.ChangeRule(address, label, rule => rule.enabled = on));
                return;
            }
            TryGetLine(place, out Section section, out int index);
            if (index < 0)
                AskNew(section);
            else if (index > 0)
                Edit("Change rule", () => Document.ChangeRule(_address, "Change rule", rule =>
                    (rule.actions[index - 1], rule.actions[index]) = (rule.actions[index], rule.actions[index - 1])));
        }

        void OnRemove(int place)
        {
            if (_address != null)
            {
                TryGetLine(place, out Section section, out int index);
                Edit("Change rule", () => Document.ChangeRule(_address, "Change rule", rule => RemoveLine(rule, section, index)));
                return;
            }
            string listed = ListedAt(place);
            if (_tab == Tab.Numbers)
                Edit("Remove " + listed, () => Document.RemoveValue(listed));
            else
                Edit("Remove rule", () => Document.RemoveRule(listed));
        }

        void AskName() => Prompt.AskForText("What should the rule be called?", _rule.name, LongestName, "OK",
            name => Edit("Rename rule", () => Document.ChangeRule(_address, "Rename rule", rule => rule.name = name)), true);

        // The copy belongs to the experience and can be about anything.
        void Copy()
        {
            string address = null;
            RuleData copy = RuleEdits.Detached(_rule, Owner);
            if (copy.name.Length > 0)
                copy.name += " copy";
            Edit("Copy rule", () => address = Document.AddRule(copy));
            OpenRule(address);
        }

        // ---- Choosing what a line is about. What is chosen takes the place of the open line, or becomes a new one.

        void AskNew(Section section)
        {
            _section = section;
            _index = -1;
            AskSubject();
        }

        // A cable was pulled from one object to another.
        void Connect(string from, string to)
        {
            CloseRule();
            _section = Section.When;
            AskWhat(from);
            _plugged = to;
        }

        void AskSubject()
        {
            var choices = new List<Choice>();
            void Add(string label, string description, Action choose) => choices.Add(new Choice { Label = label, Description = description, Choose = choose });
            string near = IsOwned ? Owner : Tools.SubjectRoots.Count == 1 ? Tools.SubjectRoots[0] : null;
            if (near != null)
                Add(_text.NameOf(":", near), IsOwned ? "The object this rule comes with" : "The selected object", () => AskWhat(near));
            switch (_section)
            {
                case Section.When:
                    Add("The game starts", "Once, at the beginning", () => Put(new TriggerData { kind = TriggerKind.Start }));
                    Add("Every few seconds", "Again and again", () => Put(new TriggerData { kind = TriggerKind.Every }));
                    Add("A number of the game", "When the score gets to 10, when the time is up", AskNumber);
                    break;
                case Section.If:
                    Add("A number of the game", "Whether the score is high enough, whether there is time left", AskNumber);
                    Add("By chance", "Only some of the time", () => Put(new ConditionData { kind = ConditionKind.Chance }));
                    break;
                case Section.Do:
                    if (Array.Exists(_rule.when, trigger => _text.Brings(_address, trigger)))
                        Add("What set it off", "The ball that came in, whatever hit it", () => AskWhat(RuleTargets.Trigger));
                    Add("The player", "Bring them somewhere, let them feel something", () => AskWhat(RuleTargets.Player));
                    Add("A number of the game", "Count something, start a clock", AskNumber);
                    Add("Wait", "What stands below it happens later", () => Put(new ActionData { kind = ActionKind.Wait }));
                    Add("The game ends", "And asks whether to play again", () => Put(new ActionData { kind = ActionKind.Finish }));
                    break;
            }
            AskFrom(null, PointAt, choices);
            View.ShowDescription(PointHelp);
            Pick(AskWhat);
        }

        // A rule an object brings along moves around with it and cannot know any other.
        void Pick(Action<string> onPicked) => Tools.PickObject(path =>
        {
            if (IsOwned && path != Owner && !path.StartsWith(Owner + "/", StringComparison.Ordinal))
            {
                Pick(onPicked);
                View.ShowDescription($"This rule comes with {_text.NameOf(_address, "")} and can only be about that. Its copy can be about anything");
                return;
            }
            onPicked(path);
        });

        void AskFrom(Action back, string question, List<Choice> choices, string newWord = null, Action<string> onNewWord = null)
        {
            Tools.StopPicking();
            _back = back;
            Ask(question, choices, true, newWord, onNewWord);
        }

        // target: a path from the experience, or what is only known while playing.
        void AskWhat(string target)
        {
            List<RuleOffers.Offer> offers;
            string root = target;
            if (RuleTargets.IsObject(target))
            {
                RuleEdits.SplitPath(target, out string id, out string part);
                root = IsOwned ? Owner : id;
                RuleEdits.SplitPath(root, out _, out string rootPart);
                ObjectData data = Find(id).FindPart(rootPart);
                part = target.Length > root.Length ? target.Substring(root.Length + 1) : "";
                offers = _section == Section.When ? RuleOffers.Triggers(data, part) : _section == Section.If ? RuleOffers.Conditions(data, part) : RuleOffers.Actions(data, part);
            }
            else
            {
                offers = RuleOffers.OfAny(target, true);
            }
            var choices = new List<Choice>();
            foreach (RuleOffers.Offer offer in offers)
            {
                RuleStep current = HasSource ? OpenStep : null;
                choices.Add(new Choice
                {
                    Label = offer.Label,
                    Description = offer.Description,
                    IsChosen = () => current != null && IsSame(current, offer.Step, root),
                    Hover = () => Tools.Mark(RuleTargets.IsObject(root) ? RuleEdits.FullPath(root, offer.Step.target) : ""),
                    Choose = () => Take(offer, root),
                });
            }
            // Parts are named where they can do something themselves.
            string name = _text.NameOf(":", root);
            AskFrom(HasSource ? null : AskSubject, _section == Section.Do ? name + " ..." : $"{NameOf(_section)} {name} ...", choices);
            Tools.Mark(RuleTargets.IsObject(root) ? root : "");
        }

        bool IsSame(RuleStep current, RuleStep offered, string root) => current.port == offered.port && KindOf(current) == KindOf(offered)
            && FullPath(current.target) == (RuleTargets.IsObject(root) ? RuleEdits.FullPath(root, offered.target) : root)
            && (!_text.IsSwitch(_address, current) || NumberOf(current) == NumberOf(offered));

        static int KindOf(RuleStep step) => step is TriggerData trigger ? (int)trigger.kind : step is ConditionData condition ? (int)condition.kind : (int)((ActionData)step).kind;

        static float NumberOf(RuleStep step) => step is TriggerData trigger ? trigger.number : step is ConditionData condition ? condition.number : ((ActionData)step).number;

        void Take(RuleOffers.Offer offer, string root)
        {
            RuleStep step = offer.Step;
            string part = step.target;
            if (RuleTargets.IsObject(root) && !IsOwned)
                step.target = RuleEdits.FullPath(root, part);
            if (step is ActionData action)
            {
                if (action.kind == ActionKind.Move)
                {
                    AskPlace(step);
                    return;
                }
                if (action.kind == ActionKind.Write && !HasSource)
                {
                    Prompt.AskForText("What should it say?", "", LongestText, "OK", words =>
                    {
                        action.text = words;
                        Put(action);
                    });
                    return;
                }
            }
            Put(step, offer.Missing == null ? (Action)null : () => AddBehaviour(RuleEdits.FullPath(root, part), offer.Missing));
        }

        void AskPlace(RuleStep step)
        {
            var action = ExperienceJson.To<ActionData>(ExperienceJson.From(step));
            void Choose(string path)
            {
                action.to = IsOwned ? path.Substring(Math.Min(path.Length, Owner.Length + 1)) : path;
                Put(action);
            }
            var choices = new List<Choice>();
            foreach (string id in Tools.SubjectRoots)
            {
                if (choices.Count < PropertyPanelView.RowsPerPage && (!IsOwned || id == Owner))
                    choices.Add(new Choice { Label = _text.NameOf(":", id), Description = "To where it is", Choose = () => Choose(id) });
            }
            AskFrom(HasSource ? null : AskSubject, "To where? Point at an object", choices);
            if (choices.Count == 0)
                View.ShowEmpty("Point at the place it should go to and press the trigger. That can be a floor, a table or an invisible object.");
            View.ShowDescription(PointHelp);
            Pick(Choose);
        }

        void AskNumber()
        {
            var choices = new List<Choice>();
            foreach (string name in Document.Data.values.Keys)
                choices.Add(new Choice { Label = name, Description = "Starts at " + Document.Data.values[name].start.ToString("0.###", CultureInfo.InvariantCulture), Choose = () => ChooseNumber(name) });
            AskFrom(AskSubject, "Which number?", choices, NewValue, typed => ChooseNumber(typed.ToLowerInvariant()));
            if (choices.Count == 0)
                View.ShowEmpty("There is no number yet. Make one, such as score or time.");
        }

        void ChooseNumber(string name)
        {
            if (_section == Section.When)
                AskWhen(name);
            else
                Put(_section == Section.If ? new ConditionData { value = name } : (RuleStep)new ActionData { kind = ActionKind.Value, value = name }, () => AddValue(name));
        }

        void AskWhen(string number) => AskFrom(HasSource ? null : AskNumber, $"When {number} ...", new List<Choice>
        {
            new Choice { Label = "gets to a number", Description = "Once, until it has been below again", Choose = () => Put(new TriggerData { kind = TriggerKind.Value, value = number }, () => AddValue(number)) },
            new Choice { Label = "changes", Description = "Every time it is another number", Choose = () => Put(new TriggerData { kind = TriggerKind.Change, value = number }, () => AddValue(number)) },
        });

        // ---- Changing the rule

        // first: what has to be done for it, undone together with it.
        void Put(RuleStep step, Action first = null)
        {
            string label = _address == null ? "Add rule" : "Change rule";
            int index = _index;
            if (HasSource)
                Keep(OpenStep, step);
            Edit(label, () =>
            {
                first?.Invoke();
                if (_address == null)
                {
                    var rule = new RuleData();
                    index = Insert(rule, step, index);
                    _address = Document.AddRule(rule);
                }
                else
                {
                    Document.ChangeRule(_address, label, rule => index = Insert(rule, step, index));
                }
            });
            if (_plugged != null)
            {
                string to = _plugged;
                _plugged = null;
                _section = Section.Do;
                _index = -1;
                AskWhat(to);
                return;
            }
            if (FieldsOf(step).Count == 0)
            {
                CloseLine();
                return;
            }
            _index = index;
            Go(Page.Fields);
        }

        // About something else, but with the same tags, numbers and colours, as far as they mean something there.
        void Keep(RuleStep before, RuleStep after)
        {
            List<SettingField> had = FieldsOf(before);
            foreach (SettingField field in FieldsOf(after))
            {
                if (had.Contains(field))
                    field.SetValue(after, field.GetValue(before));
            }
        }

        int Insert(RuleData rule, RuleStep step, int index)
        {
            Array lines = LinesOf(rule, _section);
            bool isNew = index < 0 || index >= lines.Length;
            if (isNew)
            {
                index = lines.Length;
                Array longer = Array.CreateInstance(step.GetType(), index + 1);
                lines.CopyTo(longer, 0);
                SetLines(rule, _section, longer);
                lines = longer;
            }
            lines.SetValue(step, index);
            return index;
        }

        static void RemoveLine(RuleData rule, Section section, int index)
        {
            RuleStep[] lines = LinesOf(rule, section);
            Array shorter = Array.CreateInstance(lines.GetType().GetElementType(), lines.Length - 1);
            Array.Copy(lines, 0, shorter, 0, index);
            Array.Copy(lines, index + 1, shorter, index, lines.Length - 1 - index);
            SetLines(rule, section, shorter);
        }

        static RuleStep[] LinesOf(RuleData rule, Section section) =>
            section == Section.When ? rule.when : section == Section.If ? rule.conditions : (RuleStep[])rule.actions;

        static void SetLines(RuleData rule, Section section, Array lines)
        {
            if (section == Section.When)
                rule.when = (TriggerData[])lines;
            else if (section == Section.If)
                rule.conditions = (ConditionData[])lines;
            else
                rule.actions = (ActionData[])lines;
        }

        void AddBehaviour(string path, BehaviourDefinition definition)
        {
            RuleEdits.SplitPath(path, out string id, out string part);
            Document.Change(id, "Add rule", data =>
            {
                ObjectData target = data.FindPart(part);
                ObjectBehaviours.Add(target, definition);
                if (definition.SettingsType != typeof(AreaSettings) || Loader.Objects[id].FindPart(part) is not ExperienceObject built
                    || !ObjectBounds.TryMeasure(built.transform, out Bounds bounds))
                    return;
                // Around the whole object, so that something can be in it.
                Vector3 far = Vector3.Max(bounds.max, -bounds.min);
                target.behaviours[definition.Id].ChangeSettings(definition, settings => ((AreaSettings)settings).size = 2f * (far + Vector3.one * AreaMargin));
            });
        }

        protected override void WriteEach(SettingField field, Func<object, object> change, bool counts = false)
        {
            string label = $"Change {field.Label.ToLowerInvariant()} of rule";
            Edit(label, () => Document.ChangeRule(_address, label, rule =>
            {
                RuleStep step = LinesOf(rule, _section)[_index];
                field.SetValue(step, change(field.GetValue(step)));
            }), GoesOn(field, counts));
            Remember(field, counts);
        }

        // Shows the result. A question can still be answered after the panel was closed.
        void Edit(string label, Action edit, bool continues = false)
        {
            if (!IsOpen)
                return;
            _writing = true;
            try
            {
                Tools.Change(label, edit, continues);
            }
            finally
            {
                _writing = false;
            }
            // What stopped it may be put right now. The next game will tell.
            if (_address != null)
                Loader.ForgetProblem(_address);
            _shownRevision = -1;
            Refresh();
        }

        protected override void OnTurnEnded()
        {
            _shownRevision = -1;
            Refresh();
        }

        // In a rule tags say what sets it off.
        protected override bool IsFilter(SettingField field) => true;

        protected override IEnumerable<string> CollectWords(SettingField field) => Document.Data.values.Keys;

        // ---- Reading

        string FullPath(string target) => RuleEdits.FullPath(Owner, target);

        // Not to be changed.
        RuleData Look(string address)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            Dictionary<string, RuleData> rules = id.Length == 0 ? Document.Data.rules : Find(id)?.FindPart(part)?.rules;
            return rules != null && rules.TryGetValue(key, out RuleData rule) ? rule : null;
        }

        // Null when there is no such object.
        ObjectData Find(string id)
        {
            if (_readFrom != Document || _readRevision != Document.Revision)
            {
                _read.Clear();
                _readFrom = Document;
                _readRevision = Document.Revision;
            }
            if (!_read.TryGetValue(id, out ObjectData data))
                _read[id] = data = Document.Data.objects.ContainsKey(id) ? Document.Read(id) : null;
            return data;
        }
    }
}
