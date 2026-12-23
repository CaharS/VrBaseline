using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Core;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // The shelf above the edit bar. What is picked appears in front of the player, and the shelf stays open.
    public sealed class ShelfPanel : IDisposable
    {
        const string Help = "Pick something to add it";

        readonly ExperienceLoader _loader;
        readonly EditTools _tools;
        readonly ShelfPanelView _view;
        readonly ObjectPictures _pictures;
        readonly List<string> _tabs = new List<string>();
        List<ObjectShelf.Section> _sections = new List<ObjectShelf.Section>();
        int _section;
        int _page;
        // The next place on this page that may still need a picture.
        int _nextPicture;
        // Set while a template is picked for a setting instead of an object being added. Null when nothing was picked.
        Action<string> _onChosen;
        string _help = Help;

        public ShelfPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools)
        {
            _loader = loader;
            _tools = tools;
            _pictures = new ObjectPictures(loader, PanelUi.ButtonColor);
            _view = new ShelfPanelView(parent, metersPerUnit, eventCamera, OnTab, OnPage, OnItem, OnHover);
            _view.Root.SetActive(false);
        }

        public bool IsOpen => _view.Root != null && _view.Root.activeSelf;
        public bool IsChoosing => _onChosen != null;

        int PageCount => Mathf.Max(1, (Items.Count + ShelfPanelView.ItemsPerPage - 1) / ShelfPanelView.ItemsPerPage);
        List<ObjectShelf.Item> Items => _sections[_section].Items;

        public void Dispose() => _pictures.Dispose();

        public void Open()
        {
            _onChosen = null;
            _help = Help;
            Show(_loader.Shelf());
        }

        // Answers with the id of a template, or with null for going back without one.
        public void Choose(string question, Action<string> onChosen)
        {
            _onChosen = onChosen;
            _help = question;
            List<ObjectShelf.Section> sections = _loader.Shelf();
            sections.RemoveAll(section => section.Items[0].Template == null);
            Show(sections);
        }

        void Show(List<ObjectShelf.Section> sections)
        {
            // Not every tab is there every time.
            string last = _section < _sections.Count ? _sections[_section].Title : null;
            _sections = sections;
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
            if (_view.Root != null)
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
            int first = _page * ShelfPanelView.ItemsPerPage;
            while (_nextPicture < ShelfPanelView.ItemsPerPage && first + _nextPicture < Items.Count)
            {
                ObjectShelf.Item item = Items[first + _nextPicture];
                bool known = _pictures.TryGet(item.Key, out RenderTexture picture);
                _view.ShowPicture(_nextPicture++, known ? picture : _pictures.Take(item));
                if (!known)
                    return;
            }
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
            _view.ShowDescription(_help);
            for (int i = 0; i < ShelfPanelView.ItemsPerPage; i++)
            {
                _view.ShowItem(i, ItemAt(i));
                _view.ShowPicture(i, null);
            }
            _nextPicture = 0;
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
            ShowPage();
        }

        void OnPage(int direction)
        {
            _page = (_page + direction + PageCount) % PageCount;
            ShowPage();
        }

        void OnItem(int place)
        {
            if (!(ItemAt(place) is ObjectShelf.Item item))
                return;
            if (IsChoosing)
                _onChosen(item.Template);
            else
                _tools.Add(item);
        }

        void OnHover(int place)
        {
            if (ItemAt(place) is ObjectShelf.Item item)
                _view.ShowDescription(item.Description);
        }
    }
}
