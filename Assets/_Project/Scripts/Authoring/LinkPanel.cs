using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Where something is made to follow a number all the time: a lamp gets brighter while a lever is pushed. The last
    // tab of the rules, with cables of its own.
    public sealed class LinkPanel : FieldPanel
    {
        const string PointHelp = "Point at any object and press the trigger to choose it";

        static readonly IReadOnlyList<SettingField> s_Fields = SettingsSchema.Pick(typeof(LinkData), nameof(LinkData.scale), nameof(LinkData.offset));

        readonly RuleText _text;
        readonly RuleCables _cables;
        readonly ObjectReader _reader = new ObjectReader();
        // Written like those of rules: ":glow" is a link of the experience, "door:close" one that comes with the door.
        List<string> _listed = new List<string>();
        // The open one; null while the list is shown or a new one is made.
        string _address;
        LinkData _link;
        // Of a new one: what gives the number, and what a cable was pulled to.
        string _from;
        string _plugged;
        int _shownRevision;
        string _shownSelection = "";
        bool _writing;

        // onTab: another tab of the rules was pressed.
        public LinkPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools, PromptPanel prompt, PanelPointer pointer, Action<int> onTab)
            : base(parent, metersPerUnit, eventCamera, loader, tools, prompt, pointer)
        {
            _text = new RuleText(Find, id => Document.NameOf(id));
            _cables = new RuleCables { Pressed = OpenLink, Connected = Connect };
            Actions.Back = GoBack;
            Actions.Tab = tab =>
            {
                if (tab != RulePanel.LinksTab)
                    onTab(tab);
            };
            Actions.Open = OnOpen;
            Actions.Switch = OnSwitch;
            Actions.Remove = place => Edit("Remove link", () => Document.RemoveLink(_listed[IndexOf(place)]));
        }

        protected override bool HasSource => _link != null;

        protected override string Where => "Link " + _address;

        protected override int LinesAbove => 2;

        protected override object SourceOf(SettingField field) => _link;

        // It comes with an object, and can only be about that.
        bool IsOwned => _address != null && _address[0] != ':';

        public void Open(ExperienceDocument document)
        {
            Document = document;
            View.Root.SetActive(true);
            Tools.ShowCables(_cables);
            CloseLink();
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
            if (!IsOpen || _writing || Document.Revision == _shownRevision && Selection == _shownSelection)
                return;
            if (_address != null)
            {
                _link = Document.ReadLink(_address);
                if (_link == null)
                {
                    CloseLink();
                    return;
                }
                if (Body == Page.Fields)
                {
                    RememberShown();
                    ShowEnds();
                    ShowValues();
                    return;
                }
            }
            ShowPage();
        }

        string Selection => string.Join(" ", Tools.SubjectRoots);

        void RememberShown()
        {
            _shownRevision = Document.Revision;
            _shownSelection = Selection;
            IReadOnlyList<string> ids = Tools.SubjectRoots;
            _cables.Show(Document.Data.links, new HashSet<string>(ids), _address, ids.Count == 1 ? ids[0] : null);
        }

        // ---- Showing

        protected override void ShowPage()
        {
            Turning = false;
            RememberShown();
            if (Body != Page.Choices)
                Tools.StopPicking();
            View.Clear();
            Tools.Mark();
            switch (Body)
            {
                case Page.List:
                    ShowList();
                    break;
                case Page.Fields:
                    View.ShowTitle("Link", true, null);
                    Fields = new List<SettingField>(s_Fields);
                    ShowRows();
                    ShowEnds();
                    View.ShowDescription(IsOwned ? "Comes with " + _text.NameOf(_address, "") : "Press a line to choose something else");
                    Tools.Mark(PathOf(_link.from), PathOf(_link.to));
                    break;
                case Page.Choices:
                    View.ShowTitle("Link", true, null);
                    ShowChoices();
                    break;
            }
        }

        void ShowList()
        {
            View.ShowTitle("Links", false, null);
            View.ShowTabs(RulePanel.Tabs, RulePanel.LinksTab);
            _listed = CollectLinks();
            ShowPages(_listed.Count, PropertyPanelView.LinesBesideAdd);
            for (int i = 0; i < PropertyPanelView.LinesBesideAdd && IndexOf(i) < _listed.Count; i++)
                View.ShowLine(i, ContentOf(_listed[IndexOf(i)]));
            View.ShowAdd("New link");
            if (_listed.Count == 0)
                View.ShowEmpty((Tools.HasSubject ? "Nothing is linked to it yet." : "There are no links yet.")
                    + " With one, something follows a number all the time: a lamp gets brighter while a lever is pushed.");
            else
                View.ShowDescription("Press one to change it");
        }

        // Those between objects, and what the selected ones bring along. Events inside an object are its own business.
        List<string> CollectLinks()
        {
            var addresses = new List<string>();
            var ids = new HashSet<string>(Tools.SubjectRoots);
            foreach (KeyValuePair<string, LinkData> entry in Document.Data.links)
            {
                if (ids.Count == 0 || ids.Contains(ExperienceDocument.ObjectOf(entry.Value.from)) || ids.Contains(ExperienceDocument.ObjectOf(entry.Value.to)))
                    addresses.Add(":" + entry.Key);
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

        void AddOwn(string owner, ObjectData data, List<string> addresses)
        {
            foreach (KeyValuePair<string, LinkData> entry in data.links)
            {
                string address = owner + ":" + entry.Key;
                if (_text.PortOf(address, entry.Value.from, false) is PortInfo port && !port.IsEvent)
                    addresses.Add(address);
            }
        }

        int IndexOf(int place) => PageNumber * PropertyPanelView.LinesBesideAdd + place;

        LineView.Content ContentOf(string address)
        {
            LinkData link = Document.ReadLink(address);
            return new LineView.Content
            {
                Text = _text.Say(address, link.to, true),
                Detail = (IsValue(address, link) ? "follows " : "when ") + _text.Say(address, link.from, false),
                CanOpen = IsValue(address, link),
                Button = link.enabled ? "On" : "Off",
                IsLit = link.enabled,
                CanRemove = CanRemove(address),
                IsBroken = _text.PortOf(address, link.from, false) == null || _text.PortOf(address, link.to, true) == null,
            };
        }

        bool IsValue(string address, LinkData link) => _text.PortOf(address, link.from, false) is PortInfo port && !port.IsEvent;

        // What a template brings along can only be switched off.
        bool CanRemove(string address)
        {
            int colon = address.LastIndexOf(':');
            return colon == 0 || Document.ReadInherited(address.Substring(0, colon)) is not ObjectData inherited || !inherited.links.ContainsKey(address.Substring(colon + 1));
        }

        void ShowEnds()
        {
            bool isSwitch = _text.PortOf(_address, _link.from, false) is PortInfo port && port.IsSwitch;
            string low = Number(_link.offset), high = Number(_link.scale + _link.offset);
            View.ShowHeading(isSwitch ? $"No gives {low}, yes gives {high}" : $"0 gives {low}, 1 gives {high}", "Reverse");
            if (PageNumber > 0)
                return;
            View.ShowLine(0, new LineView.Content { Text = _text.Say(_address, _link.to, true), CanOpen = !IsOwned });
            View.ShowLine(1, new LineView.Content { Text = "follows " + _text.Say(_address, _link.from, false), CanOpen = !IsOwned });
        }

        static string Number(float number) => number.ToString("0.##", CultureInfo.InvariantCulture);

        // The path from the experience of what an end is about.
        string PathOf(string end) => RuleText.FullPath(_address, end.Substring(0, end.IndexOf(':')));

        protected override void HoverLine(int place)
        {
            if (Body != Page.List || IndexOf(place) >= _listed.Count)
                return;
            string address = _listed[IndexOf(place)];
            LinkData link = Document.ReadLink(address);
            View.ShowDescription($"{_text.Say(address, link.to, true)} {(IsValue(address, link) ? "follows" : "when")} {_text.Say(address, link.from, false)}");
            Tools.Mark(RuleText.FullPath(address, link.from.Substring(0, link.from.IndexOf(':'))), RuleText.FullPath(address, link.to.Substring(0, link.to.IndexOf(':'))));
        }

        // ---- Getting around

        protected override (int Count, int PerPage) ListSize => (_listed.Count, PropertyPanelView.LinesBesideAdd);

        void GoBack()
        {
            if (Body == Page.Choices && _address != null)
                Go(Page.Fields);
            else
                CloseLink();
        }

        void CloseLink()
        {
            _address = null;
            _link = null;
            _from = null;
            _plugged = null;
            Go(Page.List);
        }

        void OpenLink(string address)
        {
            _address = address;
            _link = Document.ReadLink(address);
            Go(IsValue(address, _link) ? Page.Fields : Page.List);
            if (Body == Page.List)
                CloseLink();
        }

        void OnOpen(int place)
        {
            if (Body == Page.List)
                OpenLink(_listed[IndexOf(place)]);
            else if (place == 0)
                AskObject(true);
            else
                AskObject(false);
        }

        void OnSwitch(int place)
        {
            string address = _listed[IndexOf(place)];
            bool on = !Document.ReadLink(address).enabled;
            string label = on ? "Switch on link" : "Switch off link";
            Edit(label, () => Document.ChangeLink(address, label, link => link.enabled = on));
        }

        protected override void OnExtra()
        {
            if (Body == Page.List)
                AskObject(false);
            else if (Body == Page.Fields)
                Edit("Reverse link", () => Document.ChangeLink(_address, "Reverse link", link => (link.scale, link.offset) = (-link.scale, link.scale + link.offset)));
            else
                base.OnExtra();
        }

        // ---- Choosing the ends. Of a new link what gives the number comes first.

        // A cable was pulled from one object to another.
        public void Connect(string from, string to)
        {
            CloseLink();
            _plugged = to;
            AskPort(from, false);
        }

        void AskObject(bool isInput)
        {
            var choices = new List<Choice>();
            foreach (string path in Tools.SubjectIds)
            {
                if (choices.Count < PropertyPanelView.RowsPerPage)
                    choices.Add(new Choice { Label = _text.NameOf(":", path), Description = "The selected object", Choose = () => AskPort(path, isInput) });
            }
            Tools.StopPicking();
            Ask(isInput ? "What follows it? Point at it, or choose" : "What should it follow? Point at it, or choose", choices, true);
            if (choices.Count == 0)
                View.ShowEmpty(isInput ? "Point at what should follow it and press the trigger: a lamp, a door, a car."
                    : "Point at what gives the number and press the trigger: a lever, a button, a tank.");
            View.ShowDescription(PointHelp);
            Tools.PickObject(path => AskPort(path, isInput));
        }

        void AskPort(string path, bool isInput)
        {
            RuleEdits.SplitPath(path, out string id, out string part);
            string current = _link == null ? null : isInput ? _link.to : _link.from;
            var choices = new List<Choice>();
            foreach (RuleOffers.Offer offer in RuleOffers.Values(Find(id), part, isInput))
            {
                string target = RuleEdits.FullPath(id, offer.Step.target);
                string end = target + ":" + offer.Step.port;
                choices.Add(new Choice
                {
                    Label = offer.Label,
                    Description = isInput && FollowedBy(end) is string other ? $"Follows {other} already" : offer.Description,
                    IsChosen = () => end == current,
                    Hover = () => Tools.Mark(target),
                    Choose = () => Put(end, isInput, offer.Missing == null ? (Action)null : () => Tools.AddBehaviour(target, offer.Missing)),
                });
            }
            string name = _text.NameOf(":", id);
            Tools.StopPicking();
            Ask(isInput ? $"What of {name} follows it?" : $"What of {name} is followed?", choices, true);
            if (choices.Count == 0)
                View.ShowEmpty(isInput ? "Nothing about it can follow a number." : "It has no number to follow.");
            Tools.Mark(path);
        }

        // Another link that sets the same; null for none.
        string FollowedBy(string end)
        {
            foreach (KeyValuePair<string, LinkData> entry in Document.Data.links)
            {
                if (entry.Value.enabled && entry.Value.to == end && ":" + entry.Key != _address)
                    return _text.Say(":", entry.Value.from, false);
            }
            return null;
        }

        // first: what has to be done for it, undone together with it.
        void Put(string end, bool isInput, Action first)
        {
            if (_address != null)
            {
                Edit("Change link", () =>
                {
                    first?.Invoke();
                    Document.ChangeLink(_address, "Change link", link =>
                    {
                        if (isInput)
                            link.to = end;
                        else
                            link.from = end;
                    });
                });
                Go(Page.Fields);
                return;
            }
            if (!isInput)
            {
                if (first != null)
                    Edit("Add link", first);
                _from = end;
                if (_plugged != null)
                    AskPort(_plugged, true);
                else
                    AskObject(true);
                return;
            }
            string address = null;
            Edit("Add link", () =>
            {
                first?.Invoke();
                address = Document.AddLink(new LinkData { from = _from, to = end });
            });
            if (address != null)
                OpenLink(address);
        }

        // ---- Changing it

        protected override void WriteEach(SettingField field, Func<object, object> change, bool counts = false)
        {
            string label = $"Change {field.Label.ToLowerInvariant()} of link";
            Edit(label, () => Document.ChangeLink(_address, label, link => field.SetValue(link, change(field.GetValue(link)))), GoesOn(field, counts));
            Remember(field, counts);
        }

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
            _shownRevision = -1;
            Refresh();
        }

        protected override void OnTurnEnded()
        {
            _shownRevision = -1;
            Refresh();
        }

        protected override bool IsFilter(SettingField field) => false;

        protected override IEnumerable<string> CollectWords(SettingField field) => Array.Empty<string>();

        ObjectData Find(string id) => _reader.Find(Document, id);
    }
}
