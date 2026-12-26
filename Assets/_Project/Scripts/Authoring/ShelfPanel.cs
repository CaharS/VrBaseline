using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The shelf above the edit bar. What is picked appears in front of the player, and the shelf stays open.
    public sealed class ShelfPanel : IDisposable
    {
        const string Help = "Pick something to add it";

        readonly ExperienceLoader _loader;
        readonly EditTools _tools;
        readonly PromptPanel _prompt;
        readonly ShelfPanelView _view;
        readonly ObjectPictures _pictures;
        readonly List<string> _tabs = new List<string>();
        List<ObjectShelf.Section> _sections = new List<ObjectShelf.Section>();
        int _section;
        int _page;
        // The places on this page that still need a picture.
        readonly List<int> _missing = new List<int>();
        // Set while a template is picked for a setting instead of an object being added. Null when nothing was picked.
        Action<string> _onChosen;
        string _help = Help;
        // What the next press on one of the player's own objects does instead of adding it.
        ShelfPanelView.Change _change;

        public ShelfPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools, PromptPanel prompt)
        {
            _loader = loader;
            _tools = tools;
            _prompt = prompt;
            _pictures = new ObjectPictures(loader, PanelUi.ButtonColor);
            _view = new ShelfPanelView(parent, metersPerUnit, eventCamera, OnTab, OnPage, OnItem, OnHover, OnChange, OpenModels);
            _view.Root.SetActive(false);
            _loader.Models.Changed += OnModelsChanged;
        }

        public bool IsOpen => _view.Root != null && _view.Root.activeSelf;
        public bool IsChoosing => _onChosen != null;

        int PageCount => Mathf.Max(1, (Items.Count + ShelfPanelView.ItemsPerPage - 1) / ShelfPanelView.ItemsPerPage);
        List<ObjectShelf.Item> Items => _sections[_section].Items;

        public void Dispose()
        {
            _loader.Models.Changed -= OnModelsChanged;
            _pictures.Dispose();
        }

        public void Open()
        {
            _onChosen = null;
            _help = Help;
            _loader.Models.LookSoon();
            Show(_loader.Shelf());
        }

        // Somebody puts files into the folder while the shelf is open.
        void OnModelsChanged()
        {
            if (IsOpen && !IsChoosing && _change == ShelfPanelView.Change.None)
                Show(_loader.Shelf());
        }

        void OpenModels()
        {
            string folder = _loader.Models.Folder;
            Directory.CreateDirectory(folder);
            Application.OpenURL(new Uri(folder).AbsoluteUri);
            _view.ShowDescription("The folder is open on the computer.");
        }

        // Where the newest of the player's own objects is.
        public void OpenMine()
        {
            Open();
            _section = Mathf.Max(0, _sections.FindIndex(section => section.Title == ObjectShelf.Mine));
            _page = PageCount - 1;
            ShowPage();
        }

        // Answers with the id of a template, or with null for going back without one.
        public void Choose(string question, Action<string> onChosen)
        {
            _onChosen = onChosen;
            _help = question;
            List<ObjectShelf.Section> sections = _loader.Shelf();
            sections.RemoveAll(section => section.Items.Count == 0 || section.Items[0].Template == null);
            Show(sections);
        }

        void Show(List<ObjectShelf.Section> sections)
        {
            // Not every tab is there every time.
            string last = _section < _sections.Count ? _sections[_section].Title : null;
            _sections = sections;
            _change = ShelfPanelView.Change.None;
            _view.Root.SetActive(true);
            _section = _sections.FindIndex(section => section.Title == last);
            if (_section < 0)
            {
                _section = 0;
                _page = 0;
            }
            ShowPage();
        }

        public void Close()
        {
            _onChosen = null;
            if (_view.Root == null)
                return;
            if (IsOpen)
                _loader.ForgetOtherModels();
            _view.Root.SetActive(false);
        }

        // Another experience was opened.
        public void Restart()
        {
            Close();
            _pictures.Forget();
            _section = 0;
            _page = 0;
        }

        // Every frame while open: the missing pictures, one at a time.
        public void Update()
        {
            if (_missing.Count == 0)
                return;
            ObjectShelf.Item item = ItemAt(_missing[0]);
            // Reading models takes a while, and what they look like is only known then.
            string model = item.Object.Value<string>("model");
            if (model != null && !_loader.Models.TryGet(model, out _) && !_loader.Models.HasFailed(model))
            {
                _loader.Models.Want(model, null);
                return;
            }
            _view.ShowPicture(_missing[0], _pictures.TryGet(item.Key, out RenderTexture picture) ? picture : _pictures.Take(item));
            _missing.RemoveAt(0);
        }

        void ShowPage()
        {
            _page = Mathf.Clamp(_page, 0, PageCount - 1);
            _tabs.Clear();
            foreach (ObjectShelf.Section section in _sections)
                _tabs.Add(section.Title);
            if (IsChoosing)
                _tabs.Add("Back");
            _view.ShowTabs(_tabs, _section);
            _view.ShowPages(PageCount);
            bool models = _sections[_section].Title == ObjectShelf.Models;
            _view.ShowChanges(!IsChoosing && _sections[_section].Title == ObjectShelf.Mine, models && !Application.isMobilePlatform, _change);
            _view.ShowDescription(models && Items.Count == 0 ? "Put .glb files into your Models folder" : _change == ShelfPanelView.Change.None ? _help : $"Pick what to {_change.ToString().ToLowerInvariant()}");
            _missing.Clear();
            for (int i = 0; i < ShelfPanelView.ItemsPerPage; i++)
            {
                ObjectShelf.Item item = ItemAt(i);
                _view.ShowItem(i, item);
                RenderTexture picture = null;
                if (item != null && !_pictures.TryGet(item.Key, out picture) && item.Problem == null)
                    _missing.Add(i);
                _view.ShowPicture(i, picture);
            }
        }

        ObjectShelf.Item ItemAt(int place)
        {
            int index = _page * ShelfPanelView.ItemsPerPage + place;
            return index < Items.Count ? Items[index] : null;
        }

        void OnTab(int section)
        {
            if (section == _sections.Count)
            {
                _onChosen(null);
                return;
            }
            _section = section;
            _page = 0;
            _change = ShelfPanelView.Change.None;
            _loader.ForgetOtherModels();
            if (_sections[_section].Title == ObjectShelf.Models)
                _loader.Models.LookSoon();
            ShowPage();
        }

        void OnChange(ShelfPanelView.Change change)
        {
            _change = _change == change ? ShelfPanelView.Change.None : change;
            ShowPage();
        }

        void OnPage(int direction)
        {
            _page = (_page + direction + PageCount) % PageCount;
            _loader.ForgetOtherModels();
            ShowPage();
        }

        void OnItem(int place)
        {
            if (!(ItemAt(place) is ObjectShelf.Item item))
                return;
            if (IsChoosing)
                _onChosen(item.Template);
            else if (_change == ShelfPanelView.Change.Rename)
                _prompt.AskForText("Its name on your shelf", item.Name, VrbFile.MaxNameLength, "Rename", name => Edit(shelf => shelf.Rename(item.Template, name)));
            else if (_change == ShelfPanelView.Change.Remove)
                AskToRemove(item);
            else
                _tools.Add(item);
        }

        void AskToRemove(ObjectShelf.Item item)
        {
            if (_loader.Personal.NeededBy(item.Template) is string other)
                _prompt.Ask($"{NameOf(other)} makes new ones of {item.Name}. Remove that first.", ("OK", null));
            else
                _prompt.Ask($"Take {item.Name} off your shelf? Experiences that have it keep it.", ("Remove", () => Edit(shelf => shelf.Remove(item.Template))), ("Cancel", null));
        }

        string NameOf(string template) => Items.Find(item => item.Template == template)?.Name ?? template;

        void Edit(Action<PersonalShelf> edit)
        {
            try
            {
                edit(_loader.Personal);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                _tools.Say("Your shelf could not be saved: " + exception.Message);
            }
            if (IsOpen)
                Open();
        }

        void OnHover(int place)
        {
            if (_change == ShelfPanelView.Change.None && ItemAt(place) is ObjectShelf.Item item)
                _view.ShowDescription(item.Description);
        }
    }
}
