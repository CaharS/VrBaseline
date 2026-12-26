using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;

namespace VrBaseline.Authoring
{
    // One line of a list on a panel: what it says, which can open it, and up to two buttons behind it.
    public sealed class LineView
    {
        public struct Content
        {
            public string Text;
            // Smaller, below it. Null for none.
            public string Detail;
            public bool CanOpen;
            // What the button behind it says; null for none.
            public string Button;
            public bool IsLit;
            public bool CanRemove;
            // Stands above the lines it is about.
            public bool IsHeading;
            // Something is wrong with it.
            public bool IsBroken;
        }

        const float Gap = 3f;
        const float Inset = 8f;
        const float ButtonWidth = 60f;
        const float RemoveWidth = 34f;

        static readonly Color s_BrokenColor = new Color(1f, 0.45f, 0.4f);

        readonly GameObject _root;
        readonly Vector2 _size;
        readonly Button _open;
        readonly TextMeshProUGUI _text;
        readonly TextMeshProUGUI _detail;
        readonly Button _button;
        readonly TextMeshProUGUI _buttonText;
        readonly GameObject _remove;

        public LineView(RectTransform parent, string name, Rect area, float fontSize, float smallFontSize, Action onOpen, Action onButton, Action onRemove, Action onHover)
        {
            RectTransform root = PanelUi.CreateRect(parent, name, area);
            _root = root.gameObject;
            _size = area.size;
            var whole = new Rect(0f, 0f, _size.x, _size.y);
            _open = PanelUi.CreateButton(root, "Name", "", whole, fontSize, () => onOpen());
            _open.gameObject.AddComponent<PointerHover>().Entered += onHover;
            _text = _open.GetComponentInChildren<TextMeshProUGUI>();
            _text.alignment = TextAlignmentOptions.MidlineLeft;
            _text.overflowMode = TextOverflowModes.Ellipsis;
            _detail = PanelUi.CreateText((RectTransform)_open.transform, "Detail", whole, smallFontSize, TextAlignmentOptions.MidlineLeft);
            _detail.overflowMode = TextOverflowModes.Ellipsis;
            _detail.color = PanelUi.DimTextColor;
            _button = PanelUi.CreateButton(root, "Switch", "", whole, fontSize, () => onButton());
            _buttonText = _button.GetComponentInChildren<TextMeshProUGUI>();
            _remove = PanelUi.CreateButton(root, "Remove", "x", new Rect(_size.x - RemoveWidth, 0f, RemoveWidth, _size.y), fontSize, () => onRemove()).gameObject;
        }

        public void Show(in Content content)
        {
            _root.SetActive(true);
            // Buttons of the same kind stand below each other, also where one of them is missing.
            float behind = content.Button != null ? ButtonWidth + RemoveWidth + 2f * Gap : content.CanRemove ? RemoveWidth + Gap : 0f;
            float width = _size.x - behind;
            ((RectTransform)_open.transform).sizeDelta = new Vector2(width, _size.y);
            _open.interactable = content.CanOpen;
            PanelUi.SetColor(_open, PanelUi.ButtonColor);

            float share = content.Detail != null ? 0.54f : 1f;
            Place(_text, 0f, width, share);
            _text.text = content.Text;
            _text.color = content.IsBroken ? s_BrokenColor : PanelUi.TextColor;
            _text.fontStyle = content.IsHeading ? FontStyles.Bold : FontStyles.Normal;
            _detail.gameObject.SetActive(content.Detail != null);
            Place(_detail, share, width, 1f - share);
            _detail.text = content.Detail;

            _button.gameObject.SetActive(content.Button != null);
            _buttonText.text = content.Button;
            PanelUi.SetColor(_button, content.IsLit ? PanelUi.AccentColor : PanelUi.ButtonColor);
            var button = (RectTransform)_button.transform;
            button.anchoredPosition = new Vector2(width + Gap, 0f);
            button.sizeDelta = new Vector2(content.IsHeading ? behind - Gap : ButtonWidth, _size.y);
            _buttonText.rectTransform.sizeDelta = button.sizeDelta;
            _remove.SetActive(content.CanRemove);
        }

        public void Hide() => _root.SetActive(false);

        // From and height in parts of the line.
        void Place(TextMeshProUGUI text, float from, float width, float height)
        {
            text.rectTransform.anchoredPosition = new Vector2(Inset, -from * _size.y);
            text.rectTransform.sizeDelta = new Vector2(width - 2f * Inset, height * _size.y);
        }
    }
}
