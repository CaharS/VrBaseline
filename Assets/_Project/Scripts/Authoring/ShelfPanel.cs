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
        List<ObjectShelf.Section> _sections = new List<ObjectShelf.Section>();
        int _section;
        int _page;
        // The next place on this page that may still need a picture.
        int _nextPicture;

        public ShelfPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools)
        {
            _loader = loader;
            _tools = tools;
            _pictures = new ObjectPictures(loader, PanelUi.ButtonColor);
            _view = new ShelfPanelView(parent, metersPerUnit, eventCamera, OnTab, OnPage, OnItem, OnHover);
            _view.Root.SetActive(false);
        }

        public bool IsOpen => _view.Root != null && _view.Root.activeSelf;

        int PageCount => Mathf.Max(1, (Items.Count + ShelfPanelView.ItemsPerPage - 1) / ShelfPanelView.ItemsPerPage);
        List<ObjectShelf.Item> Items => _sections[_section].Items;

        public void Dispose() => _pictures.Dispose();

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
                return;
            }
            _sections = _loader.Shelf();
            _view.Root.SetActive(true);
            _section = Mathf.Min(_section, _sections.Count - 1);
            ShowPage();
        }

        public void Close()
        {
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
            _view.ShowTabs(_sections, _section);
            _view.ShowPages(PageCount);
            _view.ShowDescription(Help);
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
            if (ItemAt(place) is ObjectShelf.Item item)
                _tools.Add(item);
        }

        void OnHover(int place)
        {
            if (ItemAt(place) is ObjectShelf.Item item)
                _view.ShowDescription(item.Description);
        }
    }
}
