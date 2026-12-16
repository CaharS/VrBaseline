using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VrBaseline.Authoring
{
    // World-space uGUI built once in code: a header with page buttons and a fixed pool of rows.
    // Rows are rebound only when the page or a value changes.
    public sealed class SettingsPanelView
    {
        const float Width = 420f;
        const float Padding = 8f;
        const float HeaderHeight = 36f;
        const float RowHeight = 32f;
        const float RowGap = 2f;
        const float ButtonWidth = 40f;
        const float ValueWidth = 104f;
        const float HeaderFontSize = 18f;
        const float RowFontSize = 16f;

        static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.11f, 0.94f);
        static readonly Color TextColor = new Color(0.92f, 0.93f, 0.95f);
        static readonly Color ButtonColor = new Color(0.2f, 0.22f, 0.26f);
        static readonly Color ButtonHoverColor = new Color(0.32f, 0.36f, 0.42f);
        static readonly Color ButtonPressColor = new Color(0.95f, 0.55f, 0.15f);
        static readonly Color ValueColor = new Color(0.13f, 0.15f, 0.18f);

        readonly Row[] _rows;
        readonly TextMeshProUGUI _title;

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
            Action<int, int> onRowChange, Action<int> onPageChange)
        {
            float height = Padding * 2f + HeaderHeight + rowCount * (RowHeight + RowGap);

            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.layer = parent.gameObject.layer;
            var canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCamera;
            canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            canvasRect.sizeDelta = new Vector2(Width, height);
            canvasRect.localScale = Vector3.one * metersPerUnit;
            Root = canvasObject;

            Image background = canvasObject.AddComponent<Image>();
            background.color = PanelColor;

            float y = -Padding;
            CreateButton(canvasRect, "Previous", "<", Padding, y, ButtonWidth, HeaderHeight, () => onPageChange(-1));
            _title = CreateText(canvasRect, "Title", Padding + ButtonWidth, y, Width - 2f * (Padding + ButtonWidth), HeaderHeight,
                HeaderFontSize, TextAlignmentOptions.Center);
            _title.fontStyle = FontStyles.Bold;
            CreateButton(canvasRect, "Next", ">", Width - Padding - ButtonWidth, y, ButtonWidth, HeaderHeight, () => onPageChange(1));

            y -= HeaderHeight + RowGap;
            _rows = new Row[rowCount];
            for (int i = 0; i < rowCount; i++)
            {
                _rows[i] = CreateRow(canvasRect, i, y, onRowChange);
                y -= RowHeight + RowGap;
            }
        }

        public GameObject Root { get; }

        public void SetTitle(string title) => _title.text = title;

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

        Row CreateRow(RectTransform parent, int index, float y, Action<int, int> onRowChange)
        {
            var row = new Row();
            RectTransform rect = CreateRect(parent, "Row " + index, Padding, y, Width - 2f * Padding, RowHeight);
            row.Root = rect.gameObject;

            float controlsX = Width - 2f * Padding - ButtonWidth * 2f - ValueWidth - 2f * RowGap;
            row.Label = CreateText(rect, "Label", 4f, 0f, controlsX - 8f, RowHeight, RowFontSize, TextAlignmentOptions.MidlineLeft);

            row.Decrease = CreateButton(rect, "Decrease", "-", controlsX, 0f, ButtonWidth, RowHeight,
                () => onRowChange(index, -1)).gameObject;

            float valueX = controlsX + ButtonWidth + RowGap;
            row.ValueButton = CreateButton(rect, "Value", string.Empty, valueX, 0f, ValueWidth, RowHeight,
                () => onRowChange(index, 1));
            row.Value = row.ValueButton.GetComponentInChildren<TextMeshProUGUI>();

            row.Increase = CreateButton(rect, "Increase", "+", valueX + ValueWidth + RowGap, 0f, ButtonWidth, RowHeight,
                () => onRowChange(index, 1)).gameObject;
            return row;
        }

        static Button CreateButton(RectTransform parent, string name, string label, float x, float y, float width,
            float height, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rect = CreateRect(parent, name, x, y, width, height);
            Image image = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.normalColor = ButtonColor;
            colors.highlightedColor = ButtonHoverColor;
            colors.selectedColor = ButtonColor;
            colors.pressedColor = ButtonPressColor;
            colors.disabledColor = ValueColor;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
            button.onClick.AddListener(onClick);
            CreateText(rect, "Text", 0f, 0f, width, height, RowFontSize, TextAlignmentOptions.Center).text = label;
            return button;
        }

        static TextMeshProUGUI CreateText(RectTransform parent, string name, float x, float y, float width, float height,
            float fontSize, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(parent, name, x, y, width, height);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = TextColor;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.raycastTarget = false;
            return text;
        }

        static RectTransform CreateRect(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
