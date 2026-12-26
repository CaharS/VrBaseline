using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // uGUI built once in code: a header with page buttons, a fixed pool of rows and a footer for the player's real
    // things, for leaving, restarting or editing an experience, for choosing the hand that carries the panels and for
    // measuring the player. Rows are rebound only when the page or a value changes.
    public sealed class SettingsPanelView
    {
        public const float Width = 420f;
        const float Padding = 8f;
        const float HeaderHeight = 36f;
        const float RowHeight = 32f;
        const float RowGap = 2f;
        const float ButtonWidth = 40f;
        const float ValueWidth = 104f;
        const float FrameRateWidth = 72f;
        const float FooterButtonWidth = 96f;
        const float HandButtonWidth = 176f;
        const float MeasureButtonWidth = 132f;
        const float HeaderFontSize = 18f;
        const float RowFontSize = 16f;

        readonly SettingRowView[] _rows;
        readonly TextMeshProUGUI _title;
        readonly TextMeshProUGUI _frameRate;
        readonly GameObject _leave;
        readonly GameObject _restart;
        readonly GameObject _edit;
        readonly TextMeshProUGUI _editLabel;
        readonly TextMeshProUGUI _handLabel;

        public SettingsPanelView(Transform parent, float metersPerUnit, int rowCount, Camera eventCamera,
            IPanelPointer pointer, IValueTurner turner, RealFurniture furniture, Action<int, int> onRowChange, Action<int> onPageChange, SettingsPages.Actions actions)
        {
            RectTransform canvas = PanelUi.CreateCanvas(parent, new Vector2(Width, HeightOf(rowCount)), metersPerUnit, eventCamera);
            Root = canvas.gameObject;

            float y = Padding;
            PanelUi.CreateButton(canvas, "Previous", "<", new Rect(Padding, y, ButtonWidth, HeaderHeight), RowFontSize, () => onPageChange(-1));
            _title = PanelUi.CreateText(canvas, "Title", new Rect(Padding + ButtonWidth, y, Width - 2f * (Padding + ButtonWidth), HeaderHeight),
                HeaderFontSize, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            PanelUi.CreateButton(canvas, "Next", ">", new Rect(Width - Padding - ButtonWidth, y, ButtonWidth, HeaderHeight), RowFontSize, () => onPageChange(1));

            y += HeaderHeight + RowGap;
            _rows = new SettingRowView[rowCount];
            for (int i = 0; i < rowCount; i++)
            {
                int index = i;
                _rows[i] = new SettingRowView(canvas, "Row " + i, new Rect(Padding, y, Width - 2f * Padding, RowHeight), ButtonWidth, ValueWidth, RowFontSize,
                    false, direction => onRowChange(index, direction), () => onRowChange(index, 1), pointer, turner, index);
                y += RowHeight + RowGap;
            }

            y += Padding;
            RealThings = new RealThingsRow(canvas, new Rect(Padding, y, Width - 2f * Padding, HeaderHeight), Padding, RowFontSize, furniture);
            y += HeaderHeight + Padding;
            _leave = PanelUi.CreateButton(canvas, "Leave", "Hub", new Rect(Padding, y, FooterButtonWidth, HeaderHeight),
                RowFontSize, () => actions.Leave()).gameObject;
            _restart = PanelUi.CreateButton(canvas, "Restart", "Restart", new Rect(Padding * 2f + FooterButtonWidth, y, FooterButtonWidth, HeaderHeight),
                RowFontSize, () => actions.Restart()).gameObject;
            Button edit = PanelUi.CreateButton(canvas, "Edit", "Edit", new Rect(Padding * 3f + FooterButtonWidth * 2f, y, FooterButtonWidth, HeaderHeight),
                RowFontSize, () => actions.Edit());
            _edit = edit.gameObject;
            _editLabel = edit.GetComponentInChildren<TextMeshProUGUI>();
            y += HeaderHeight + Padding;
            if (actions.SwitchHand != null)
                _handLabel = PanelUi.CreateButton(canvas, "Switch Hand", "", new Rect(Padding, y, HandButtonWidth, HeaderHeight),
                    RowFontSize, () => actions.SwitchHand()).GetComponentInChildren<TextMeshProUGUI>();
            if (actions.Measure != null)
                PanelUi.CreateButton(canvas, "Measure", "Measure me", new Rect(Padding * 2f + HandButtonWidth, y, MeasureButtonWidth, HeaderHeight),
                    RowFontSize, () => actions.Measure());
            _frameRate = PanelUi.CreateText(canvas, "Frame Rate", new Rect(Width - Padding - FrameRateWidth, y, FrameRateWidth, HeaderHeight),
                RowFontSize, TextAlignmentOptions.MidlineRight);
            _frameRate.color = PanelUi.DimTextColor;
            ShowExperienceButtons(false, false);
        }

        public GameObject Root { get; }

        public static float HeightOf(int rowCount) => Padding * 5f + HeaderHeight * 4f + (rowCount + 1) * RowGap + rowCount * RowHeight;

        public RealThingsRow RealThings { get; }

        public void SetTitle(string title) => _title.text = title;

        public void SetFrameRate(int framesPerSecond) => _frameRate.SetText("{0} fps", framesPerSecond);

        public void ShowExperienceButtons(bool show, bool editing)
        {
            _leave.SetActive(show);
            _restart.SetActive(show);
            _edit.SetActive(show);
            _editLabel.text = editing ? "Play" : "Edit";
        }

        public void ShowPanelHand(bool right) => _handLabel.text = right ? "Panels: right hand" : "Panels: left hand";

        public void ShowRow(int index, SettingField field, object settings) => _rows[index].Show(field, settings);

        public void RefreshValue(int index, SettingField field, object settings) => _rows[index].Refresh(field, settings);

        public void HideRow(int index) => _rows[index].Hide();
    }
}
