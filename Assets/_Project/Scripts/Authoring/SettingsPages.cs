using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The pages of settings and what pressing them does. Controls are generated from ExperienceSettings, and after them
    // come the player's own measures, which belong to no experience.
    public sealed class SettingsPages : IValueTurner
    {
        const int RowsPerPage = 8;
        public static readonly float Height = SettingsPanelView.HeightOf(RowsPerPage);

        // What the buttons below the pages do. The last two are only for someone in the headset, null elsewhere.
        public struct Actions
        {
            public Action Leave;
            public Action Restart;
            public Action Edit;
            public Action SwitchHand;
            public Action Measure;
        }

        readonly ExperienceSettingsSource _source;
        // Missing in test scenes, which have no hub to go back to.
        readonly ExperienceSession _session;
        readonly PlayerBody _body;
        readonly List<SettingSection> _sections;
        readonly List<Vector2Int> _pages = new List<Vector2Int>();
        readonly int _bodySection;
        readonly SettingsPanelView _view;
        int _page;
        // A value follows the hand: where the experience was after the last change, -1 before the first one.
        int _turnRevision;
        float _turnStep;

        public SettingsPages(Transform parent, float metersPerUnit, Camera eventCamera, IPanelPointer pointer, ExperienceSettingsSource source,
            ExperienceSession session, PlayerBody body, RealFurniture furniture, in Actions actions)
        {
            _source = source;
            _session = session;
            _body = body;
            _sections = new List<SettingSection>(SettingsSchema.Build(typeof(ExperienceSettings)));
            _bodySection = _sections.Count;
            _sections.AddRange(SettingsSchema.Build(typeof(BodyMeasures)));
            for (int s = 0; s < _sections.Count; s++)
            {
                for (int start = 0; start < _sections[s].Fields.Count; start += RowsPerPage)
                    _pages.Add(new Vector2Int(s, start));
            }
            _view = new SettingsPanelView(parent, metersPerUnit, RowsPerPage, eventCamera, pointer, this, furniture, OnRowChange, OnPageChange, actions);
        }

        public GameObject Root => _view.Root;

        public void Show(bool visible)
        {
            _view.Root.SetActive(visible);
            _source.SettingsApplied -= OnSettingsApplied;
            if (!visible)
                return;
            _source.SettingsApplied += OnSettingsApplied;
            Refresh();
        }

        // Another experience, or the switch between playing and editing.
        public void Refresh()
        {
            _view.ShowExperienceButtons(_session != null && !_session.InHub, _session != null && _session.Editing);
            _view.RealThings.Show(_source.Settings.player.realThings);
            ShowPage(_page);
        }

        public void SetFrameRate(int framesPerSecond) => _view.SetFrameRate(framesPerSecond);

        public void ShowPanelHand(bool right) => _view.ShowPanelHand(right);

        void ShowPage(int page)
        {
            if (_pages.Count == 0)
                return;

            _page = (page % _pages.Count + _pages.Count) % _pages.Count;
            Vector2Int entry = _pages[_page];
            SettingSection section = _sections[entry.x];
            _view.SetTitle(_pages.Count > 1 ? $"{section.Title}  {_page + 1}/{_pages.Count}" : section.Title);

            object settings = Settings;
            for (int i = 0; i < RowsPerPage; i++)
            {
                int fieldIndex = entry.y + i;
                if (fieldIndex < section.Fields.Count)
                    _view.ShowRow(i, section.Fields[fieldIndex], settings);
                else
                    _view.HideRow(i);
            }
        }

        bool TryGetField(int row, out SettingField field)
        {
            Vector2Int entry = _pages[_page];
            IReadOnlyList<SettingField> fields = _sections[entry.x].Fields;
            int index = entry.y + row;
            field = index < fields.Count ? fields[index] : null;
            return field != null;
        }

        void OnRowChange(int row, int direction)
        {
            if (TryGetField(row, out SettingField field))
                Change(field, settings => field.Change(settings, direction));
        }

        bool ShowsBody => _pages[_page].x >= _bodySection;

        // What the page on show changes.
        object Settings => ShowsBody ? _body.Measures : _source.Settings;

        void Change(SettingField field, Action<object> edit)
        {
            if (ShowsBody)
            {
                edit(_body.Measures);
                _body.Apply();
                RefreshValues();
                return;
            }
            // While playing a change is only tried out; while editing it becomes part of the experience.
            if (_session != null && _session.Editing)
            {
                _session.Document.ChangeSettings("Change " + field.Label, edit);
                return;
            }
            edit(_source.Settings);
            _source.Apply();
        }

        bool IValueTurner.StartTurn(int place)
        {
            TryGetField(place, out SettingField field);
            _turnRevision = -1;
            _turnStep = field.Kind == SettingKind.Number ? field.StepNow(Settings) : 0f;
            return field.HasTenths;
        }

        bool IValueTurner.Turn(int place, int count, bool tenths)
        {
            if (count == 0)
                return false;
            TryGetField(place, out SettingField field);
            object settings = Settings;
            object before = field.GetValue(settings);
            field.Turn(settings, count, tenths, _turnStep);
            object after = field.GetValue(settings);
            field.SetValue(settings, before);
            if (Equals(after, before))
                return false;
            // All of it is one step to undo.
            ExperienceDocument document = _session != null && _session.Editing && !ShowsBody ? _session.Document : null;
            using (document != null && document.Revision == _turnRevision ? document.GroupWithLast("Change " + field.Label) : null)
                Change(field, changed => field.SetValue(changed, after));
            _turnRevision = document != null ? document.Revision : -1;
            return true;
        }

        void IValueTurner.EndTurn()
        {
        }

        void OnPageChange(int direction) => ShowPage(_page + direction);

        void OnSettingsApplied()
        {
            RefreshValues();
            _view.RealThings.Show(_source.Settings.player.realThings);
        }

        void RefreshValues()
        {
            object settings = Settings;
            for (int i = 0; i < RowsPerPage; i++)
            {
                if (TryGetField(i, out SettingField field))
                    _view.RefreshValue(i, field, settings);
            }
        }
    }
}
