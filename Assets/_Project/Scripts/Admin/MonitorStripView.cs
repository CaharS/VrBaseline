using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;

namespace VrBaseline.Admin
{
    // The buttons along the top of the monitor: where to be, and what else to show.
    public sealed class MonitorStripView
    {
        const float Padding = 4f;
        const float Gap = 4f;
        const float ButtonWidth = 84f;
        const float ButtonHeight = 32f;
        const float RateWidth = 72f;
        const float FontSize = 15f;
        const int ButtonCount = 7;
        public const float Width = Padding * 2f + ButtonCount * (ButtonWidth + Gap) + RateWidth;
        public const float Height = Padding * 2f + ButtonHeight;

        public struct Actions
        {
            public Action Headset;
            public Action Hub;
            public Action Restart;
            public Action Edit;
            public Action Settings;
            public Action Fog;
            public Action Keys;
        }

        readonly GameObject _hub;
        readonly GameObject _restart;
        readonly GameObject _edit;
        readonly TextMeshProUGUI _editLabel;
        readonly Button _settings;
        readonly Button _fog;
        readonly Button _keys;
        readonly TextMeshProUGUI _rate;

        public MonitorStripView(RectTransform parent, Actions actions)
        {
            parent.gameObject.AddComponent<Image>().color = PanelUi.PanelColor;
            float x = Padding;
            Button Create(string name, Action onClick)
            {
                Button button = PanelUi.CreateButton(parent, name, name, new Rect(x, Padding, ButtonWidth, ButtonHeight), FontSize, () => onClick());
                x += ButtonWidth + Gap;
                return button;
            }
            Create("Headset", actions.Headset);
            _settings = Create("Settings", actions.Settings);
            _fog = Create("Fog", actions.Fog);
            _keys = Create("Keys", actions.Keys);
            _hub = Create("Hub", actions.Hub).gameObject;
            _restart = Create("Restart", actions.Restart).gameObject;
            _edit = Create("Edit", actions.Edit).gameObject;
            _editLabel = _edit.GetComponentInChildren<TextMeshProUGUI>();
            _rate = PanelUi.CreateText(parent, "Frame Rate", new Rect(x, Padding, RateWidth - Padding, ButtonHeight), FontSize, TextAlignmentOptions.MidlineRight);
            _rate.color = PanelUi.DimTextColor;
        }

        // elsewhere: someone in the headset has the tools.
        public void Show(bool inHub, bool editing, bool elsewhere)
        {
            _hub.SetActive(!inHub);
            _restart.SetActive(!inHub);
            _edit.SetActive(!inHub);
            _editLabel.text = !editing ? "Edit" : elsewhere ? "Edit here" : "Play";
        }

        public void ShowOpen(bool settings, bool fog, bool keys)
        {
            PanelUi.SetColor(_settings, settings ? PanelUi.AccentColor : PanelUi.ButtonColor);
            PanelUi.SetColor(_fog, fog ? PanelUi.AccentColor : PanelUi.ButtonColor);
            PanelUi.SetColor(_keys, keys ? PanelUi.AccentColor : PanelUi.ButtonColor);
        }

        public void SetFrameRate(int framesPerSecond) => _rate.SetText("{0} fps", framesPerSecond);
    }
}
