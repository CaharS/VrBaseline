using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // Tabs, a page of pictures with names, and a line about the one pointed at. As wide as the edit bar.
    public sealed class ShelfPanelView
    {
        public const int ItemsPerPage = Columns * Rows;
        public const int MostTabs = 5;
        const int Columns = 4;
        const int Rows = 3;
        const float Width = 400f;
        const float Padding = 8f;
        const float Gap = 4f;
        const float TabHeight = 36f;
        const float FooterHeight = 40f;
        const float PageButtonWidth = 40f;
        const float ItemWidth = (Width - 2f * Padding - (Columns - 1) * Gap) / Columns;
        const float NameHeight = 32f;
        const float ItemHeight = ItemWidth + NameHeight;
        const float FontSize = 14f;
        const float SmallFontSize = 12.5f;
        public const float Height = 2f * Padding + TabHeight + Rows * (ItemHeight + Gap) + Gap + FooterHeight;

        readonly Button[] _tabs = new Button[MostTabs];
        readonly TextMeshProUGUI[] _tabLabels = new TextMeshProUGUI[MostTabs];
        readonly Button[] _items = new Button[ItemsPerPage];
        readonly RawImage[] _pictures = new RawImage[ItemsPerPage];
        readonly TextMeshProUGUI[] _names = new TextMeshProUGUI[ItemsPerPage];
        readonly GameObject _previous;
        readonly GameObject _next;
        readonly TextMeshProUGUI _description;

        public ShelfPanelView(Transform parent, float metersPerUnit, Camera eventCamera, Action<int> onTab, Action<int> onPage,
            Action<int> onItem, Action<int> onHover)
        {
            RectTransform canvas = PanelUi.CreateCanvas(parent, new Vector2(Width, Height), metersPerUnit, eventCamera);
            Root = canvas.gameObject;
            for (int i = 0; i < MostTabs; i++)
            {
                int index = i;
                _tabs[i] = PanelUi.CreateButton(canvas, "Tab " + i, "", new Rect(Padding, Padding, 1f, TabHeight), FontSize, () => onTab(index));
                _tabLabels[i] = _tabs[i].GetComponentInChildren<TextMeshProUGUI>();
            }

            float top = Padding + TabHeight + Gap;
            for (int i = 0; i < ItemsPerPage; i++)
            {
                int index = i;
                _items[i] = PanelUi.CreateButton(canvas, "Item " + i, null, new Rect(Padding + i % Columns * (ItemWidth + Gap),
                    top + i / Columns * (ItemHeight + Gap), ItemWidth, ItemHeight), FontSize, () => onItem(index));
                var rect = (RectTransform)_items[i].transform;
                _pictures[i] = PanelUi.CreateRect(rect, "Picture", new Rect(2f, 2f, ItemWidth - 4f, ItemWidth - 4f)).gameObject.AddComponent<RawImage>();
                _pictures[i].raycastTarget = false;
                _names[i] = PanelUi.CreateText(rect, "Name", new Rect(2f, ItemWidth, ItemWidth - 4f, NameHeight - 2f), SmallFontSize, TextAlignmentOptions.Center);
                _names[i].textWrappingMode = TextWrappingModes.Normal;
                _items[i].gameObject.AddComponent<PointerHover>().Entered += () => onHover(index);
            }

            float bottom = Height - Padding - FooterHeight;
            _previous = PanelUi.CreateButton(canvas, "Previous", "<", new Rect(Padding, bottom, PageButtonWidth, FooterHeight), FontSize, () => onPage(-1)).gameObject;
            _next = PanelUi.CreateButton(canvas, "Next", ">", new Rect(Width - Padding - PageButtonWidth, bottom, PageButtonWidth, FooterHeight), FontSize, () => onPage(1)).gameObject;
            float textStart = Padding + PageButtonWidth + 2f * Gap;
            _description = PanelUi.CreateText(canvas, "Description", new Rect(textStart, bottom, Width - 2f * textStart, FooterHeight), SmallFontSize, TextAlignmentOptions.Center);
            _description.textWrappingMode = TextWrappingModes.Normal;
            _description.overflowMode = TextOverflowModes.Ellipsis;
            _description.color = PanelUi.DimTextColor;
        }

        public GameObject Root { get; }

        public void ShowTabs(IReadOnlyList<ObjectShelf.Section> sections, int chosen)
        {
            int count = Mathf.Min(sections.Count, MostTabs);
            float width = (Width - 2f * Padding - (count - 1) * Gap) / count;
            for (int i = 0; i < MostTabs; i++)
            {
                _tabs[i].gameObject.SetActive(i < count);
                if (i >= count)
                    continue;
                var rect = (RectTransform)_tabs[i].transform;
                rect.anchoredPosition = new Vector2(Padding + i * (width + Gap), -Padding);
                rect.sizeDelta = new Vector2(width, TabHeight);
                _tabLabels[i].rectTransform.sizeDelta = rect.sizeDelta;
                _tabLabels[i].text = sections[i].Title;
                PanelUi.SetColor(_tabs[i], i == chosen ? PanelUi.AccentColor : PanelUi.ButtonColor);
            }
        }

        public void ShowItem(int index, ObjectShelf.Item item)
        {
            _items[index].gameObject.SetActive(item != null);
            if (item != null)
                _names[index].text = item.Name;
        }

        // Null until the picture is taken.
        public void ShowPicture(int index, Texture picture)
        {
            _pictures[index].texture = picture;
            _pictures[index].enabled = picture != null;
        }

        public void ShowPages(int pageCount)
        {
            _previous.SetActive(pageCount > 1);
            _next.SetActive(pageCount > 1);
        }

        public void ShowDescription(string text) => _description.text = text;
    }
}
