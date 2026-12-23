using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;

namespace VrBaseline.Authoring
{
    // World-space uGUI built once in code: a header with page buttons, a fixed pool of rows and a footer for
    // leaving, restarting or editing an experience and for choosing the hand that carries the panels. Rows are rebound only when the page or a value changes.
    public sealed class SettingsPanelView
    {
        const float Width = 420f;
        const float Padding = 8f;
        const float HeaderHeight = 36f;
        const float RowHeight = 32f;
        const float RowGap = 2f;
        const float ButtonWidth = 40f;
        const float ValueWidth = 104f;
        const float FrameRateWidth = 88f;
        const float FooterButtonWidth = 96f;
        const float HandButtonWidth = 200f;
        const float HeaderFontSize = 18f;
        const float RowFontSize = 16f;

        readonly Row[] _rows;
        readonly TextMeshProUGUI _title;
        readonly TextMeshProUGUI _frameRate;
        readonly GameObject _leave;
        readonly GameObject _restart;
        readonly GameObject _edit;
        readonly TextMeshProUGUI _editLabel;
        readonly TextMeshProUGUI _handLabel;

        sealed class Row
        {
            public GameObject Root;
            public TextMeshProUGUI Label;
            public TextMeshProUGUI Value;
            public Button ValueButton;
            public GameObject Decrease;
            public GameObject Increase;
        }

        public SettingsPanelView(Transform parent, float metersPerUnit, int rowCount, Camera eventCamera,
            Action<int, int> onRowChange, Action<int> onPageChange, Action onLeave, Action onRestart, Action onEdit, Action onSwitchHand)
        {
            float height = Padding * 4f + HeaderHeight * 3f + (rowCount + 1) * RowGap + rowCount * RowHeight;
            RectTransform canvas = PanelUi.CreateCanvas(parent, new Vector2(Width, height), metersPerUnit, eventCamera);
            Root = canvas.gameObject;

            float y = Padding;
            PanelUi.CreateButton(canvas, "Previous", "<", new Rect(Padding, y, ButtonWidth, HeaderHeight), RowFontSize, () => onPageChange(-1));
            _title = PanelUi.CreateText(canvas, "Title", new Rect(Padding + ButtonWidth, y, Width - 2f * (Padding + ButtonWidth), HeaderHeight),
                HeaderFontSize, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            PanelUi.CreateButton(canvas, "Next", ">", new Rect(Width - Padding - ButtonWidth, y, ButtonWidth, HeaderHeight), RowFontSize, () => onPageChange(1));

            y += HeaderHeight + RowGap;
            _rows = new Row[rowCount];
            for (int i = 0; i < rowCount; i++)
            {
                _rows[i] = CreateRow(canvas, i, y, onRowChange);
                y += RowHeight + RowGap;
            }

            y += Padding;
            _leave = PanelUi.CreateButton(canvas, "Leave", "Hub", new Rect(Padding, y, FooterButtonWidth, HeaderHeight),
                RowFontSize, () => onLeave()).gameObject;
            _restart = PanelUi.CreateButton(canvas, "Restart", "Restart", new Rect(Padding * 2f + FooterButtonWidth, y, FooterButtonWidth, HeaderHeight),
                RowFontSize, () => onRestart()).gameObject;
            Button edit = PanelUi.CreateButton(canvas, "Edit", "Edit", new Rect(Padding * 3f + FooterButtonWidth * 2f, y, FooterButtonWidth, HeaderHeight),
                RowFontSize, () => onEdit());
            _edit = edit.gameObject;
            _editLabel = edit.GetComponentInChildren<TextMeshProUGUI>();
            y += HeaderHeight + Padding;
            _handLabel = PanelUi.CreateButton(canvas, "Switch Hand", "", new Rect(Padding, y, HandButtonWidth, HeaderHeight),
                RowFontSize, () => onSwitchHand()).GetComponentInChildren<TextMeshProUGUI>();
            _frameRate = PanelUi.CreateText(canvas, "Frame Rate", new Rect(Width - Padding - FrameRateWidth, y, FrameRateWidth, HeaderHeight),
                RowFontSize, TextAlignmentOptions.MidlineRight);
            _frameRate.color = PanelUi.DimTextColor;
            ShowExperienceButtons(false, false);
        }

        public GameObject Root { get; }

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

        public void ShowRow(int index, SettingField field, object settings)
        {
            Row row = _rows[index];
            row.Root.SetActive(true);
            row.Label.text = field.Label;
            row.Value.text = field.Format(settings);

            bool toggle = field.Kind == SettingKind.Toggle;
            row.Decrease.SetActive(!toggle);
            row.Increase.SetActive(!toggle);
            row.ValueButton.interactable = toggle;
        }

        public void RefreshValue(int index, SettingField field, object settings) =>
            _rows[index].Value.text = field.Format(settings);

        public void HideRow(int index) => _rows[index].Root.SetActive(false);

        static Row CreateRow(RectTransform parent, int index, float y, Action<int, int> onRowChange)
        {
            var row = new Row();
            RectTransform rect = PanelUi.CreateRect(parent, "Row " + index, new Rect(Padding, y, Width - 2f * Padding, RowHeight));
            row.Root = rect.gameObject;

            float controlsX = Width - 2f * Padding - ButtonWidth * 2f - ValueWidth - 2f * RowGap;
            row.Label = PanelUi.CreateText(rect, "Label", new Rect(4f, 0f, controlsX - 8f, RowHeight), RowFontSize, TextAlignmentOptions.MidlineLeft);

            row.Decrease = PanelUi.CreateButton(rect, "Decrease", "-", new Rect(controlsX, 0f, ButtonWidth, RowHeight), RowFontSize,
                () => onRowChange(index, -1)).gameObject;

            float valueX = controlsX + ButtonWidth + RowGap;
            row.ValueButton = PanelUi.CreateButton(rect, "Value", string.Empty, new Rect(valueX, 0f, ValueWidth, RowHeight), RowFontSize,
                () => onRowChange(index, 1));
            row.Value = row.ValueButton.GetComponentInChildren<TextMeshProUGUI>();

            row.Increase = PanelUi.CreateButton(rect, "Increase", "+", new Rect(valueX + ValueWidth + RowGap, 0f, ButtonWidth, RowHeight), RowFontSize,
                () => onRowChange(index, 1)).gameObject;
            return row;
        }
    }
}
