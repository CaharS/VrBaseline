using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // The library on the hub wall: browse, play, edit, rename, copy and delete experiences.
    public class HubPanel : MonoBehaviour
    {
        [SerializeField] ExperienceSession _session;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] PromptPanel _prompt;
        [SerializeField] Camera _camera;
        [SerializeField] float _metersPerUnit = 0.0026f;

        readonly Texture2D[] _covers = new Texture2D[HubPanelView.CardsPerPage];
        readonly LibraryEntry[] _shown = new LibraryEntry[HubPanelView.CardsPerPage];
        HubPanelView _view;
        // By file, because every refresh makes new entries.
        string _selected;
        string _notice;
        int _page;
        bool _confirmDelete;
        bool _working;

        IReadOnlyList<LibraryEntry> Entries => _session.Library.Entries;
        int PageCount => Mathf.Max(1, (Entries.Count + HubPanelView.CardsPerPage - 1) / HubPanelView.CardsPerPage);

        void OnEnable()
        {
            _view ??= new HubPanelView(transform, _metersPerUnit, _camera, this);
            _pointer.SetInUse(this, true);
            _session.Changed += OnChanged;
            _notice = null;
            _confirmDelete = false;
            _selected = _session.LastLocation ?? _selected;
            // The session may not have woken up yet; its first Changed fills the wall.
            if (_session.Library != null)
                Show();
        }

        void OnDisable()
        {
            _session.Changed -= OnChanged;
            _pointer.SetInUse(this, false);
            ReleaseCovers();
        }

        void OnChanged()
        {
            _notice = null;
            Show();
        }

        public void TurnPage(int direction)
        {
            _page = (_page + direction + PageCount) % PageCount;
            _selected = null;
            _notice = null;
            _confirmDelete = false;
            Show();
        }

        public void SelectCard(int card)
        {
            int index = _page * HubPanelView.CardsPerPage + card;
            if (index >= Entries.Count)
                return;
            _selected = Entries[index].Location;
            _notice = null;
            _confirmDelete = false;
            Show();
        }

        public void PlaySelected()
        {
            LibraryEntry entry = Selected();
            if (entry != null && !_working)
                _session.Play(entry);
        }

        public void EditSelected()
        {
            LibraryEntry entry = Selected();
            if (entry != null && !_working)
                _session.Edit(entry);
        }

        public void CopySelected()
        {
            LibraryEntry entry = Selected();
            if (entry != null)
                WriteFile(entry, "copied", _session.Library.Copy);
        }

        public void RenameSelected()
        {
            LibraryEntry entry = Selected();
            if (entry != null && !entry.IsBuiltIn && !_working)
                _prompt.AskForText("New name", entry.Manifest.name, VrbFile.MaxNameLength, "Rename",
                    name => WriteFile(entry, "renamed", renamed => _session.Library.Rename(renamed, name)));
        }

        // Shows the file that comes out of it.
        async void WriteFile(LibraryEntry entry, string what, Func<LibraryEntry, Awaitable<string>> write)
        {
            if (_working)
                return;
            _working = true;
            try
            {
                string written = await write(entry);
                await _session.Library.Refresh();
                _selected = written;
                _notice = null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"'{entry.Manifest.name}' could not be {what}: {exception.Message}");
                _notice = $"Could not be {what}: {exception.Message}";
            }
            _working = false;
            if (this != null && isActiveAndEnabled)
                Show();
        }

        // The first press asks, the second one deletes.
        public void DeleteSelected()
        {
            LibraryEntry entry = Selected();
            if (entry == null || entry.IsBuiltIn || _working)
                return;
            if (!_confirmDelete)
            {
                _confirmDelete = true;
                Show();
                return;
            }
            _confirmDelete = false;
            try
            {
                _session.Library.Delete(entry);
                _selected = null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"'{entry.Manifest.name}' could not be deleted: {exception.Message}", this);
                _notice = "Could not be deleted: " + exception.Message;
            }
            Show();
        }

        public void OpenFolder()
        {
            string folder = _session.Library.Folder;
            System.IO.Directory.CreateDirectory(folder);
            Application.OpenURL(new Uri(folder).AbsoluteUri);
            _notice = "The folder is open on the computer.";
            Show();
        }

        LibraryEntry Selected()
        {
            int index = IndexOf(_selected);
            return index >= 0 ? Entries[index] : null;
        }

        int IndexOf(string location)
        {
            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Location == location)
                    return i;
            }
            return -1;
        }

        void Show()
        {
            // The chosen card is always on the page shown.
            int chosen = IndexOf(_selected);
            if (chosen >= 0)
            {
                _page = chosen / HubPanelView.CardsPerPage;
            }
            else
            {
                _page = Mathf.Clamp(_page, 0, PageCount - 1);
                _selected = Entries.Count > 0 ? Entries[_page * HubPanelView.CardsPerPage].Location : null;
            }

            _view.ShowPage(_page, PageCount, Entries.Count == 0 ? "Loading..." : "");
            Texture selectedCover = null;
            for (int i = 0; i < HubPanelView.CardsPerPage; i++)
            {
                int index = _page * HubPanelView.CardsPerPage + i;
                LibraryEntry entry = index < Entries.Count ? Entries[index] : null;
                if (entry != _shown[i])
                {
                    ReleaseCover(i);
                    _shown[i] = entry;
                    if (entry != null)
                        _covers[i] = CoverImage.Decode(entry.Cover);
                }
                bool selected = entry != null && entry.Location == _selected;
                if (selected)
                    selectedCover = _covers[i];
                _view.ShowCard(i, entry, _covers[i], selected);
            }
            _view.ShowDetail(Selected(), selectedCover, _notice, _confirmDelete);
        }

        void ReleaseCovers()
        {
            for (int i = 0; i < _covers.Length; i++)
                ReleaseCover(i);
        }

        void ReleaseCover(int card)
        {
            if (_covers[card] != null)
                Destroy(_covers[card]);
            _covers[card] = null;
            _shown[card] = null;
        }
    }
}
