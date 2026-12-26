using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VrBaseline.Core
{
    // A line of text and the keys to write it with, pressed by the panel ray. A real keyboard writes into it as well.
    public sealed class KeyboardView
    {
        const float Key = 52f;
        const float Gap = 6f;
        const float TextHeight = 56f;
        const float WideKey = Key * 1.5f + Gap * 0.5f;
        const float FontSize = 26f;
        const float SmallFontSize = 19f;
        const int Columns = 10;
        public const float Width = Columns * (Key + Gap) - Gap;
        public const float Height = TextHeight + 5f * (Key + Gap);

        static readonly string[] s_Letters = { "1234567890", "qwertyuiop", "asdfghjkl", "zxcvbnm" };
        static readonly string[] s_Symbols = { ".,!?'\"-_&+", "()#@:;/*=%", "çğıİöşüäé", "ñßàèêôå" };
        // Keys without a letter are left out.
        static readonly string[] s_Numbers = { "1234567890", "    -.    ", "         ", "       " };

        readonly List<(TextMeshProUGUI Label, int Row, int Column)> _keys = new List<(TextMeshProUGUI, int, int)>();
        readonly TextMeshProUGUI _line;
        readonly TextMeshProUGUI _pageLabel;
        readonly Button _shiftKey;
        readonly GameObject _pageKey;
        readonly GameObject _space;
        int _maxLength;
        bool _symbols;
        bool _numbers;
        // For one letter. The first one of a name is a capital by itself.
        bool _shift;

        public event Action Changed;

        public KeyboardView(RectTransform parent, Vector2 position)
        {
            RectTransform root = PanelUi.CreateRect(parent, "Keyboard", new Rect(position.x, position.y, Width, Height));
            Root = root.gameObject;
            RectTransform field = PanelUi.CreateRect(root, "Text", new Rect(0f, 0f, Width, TextHeight));
            field.gameObject.AddComponent<Image>().color = PanelUi.ValueColor;
            _line = PanelUi.CreateText(field, "Line", new Rect(12f, 0f, Width - 24f, TextHeight), FontSize, TextAlignmentOptions.MidlineLeft);
            _line.enableAutoSizing = true;
            _line.fontSizeMin = 12f;
            _line.fontSizeMax = FontSize;

            float y = TextHeight + Gap;
            for (int row = 0; row < s_Letters.Length; row++)
            {
                int count = s_Letters[row].Length;
                float x = (Width - count * (Key + Gap) + Gap) * 0.5f;
                for (int column = 0; column < count; column++)
                {
                    int r = row, c = column;
                    Button key = PanelUi.CreateButton(root, "Key " + s_Letters[row][column], "", new Rect(x, y, Key, Key), FontSize, () => Write(LetterAt(r, c)));
                    _keys.Add((key.GetComponentInChildren<TextMeshProUGUI>(), row, column));
                    x += Key + Gap;
                }
                if (row == s_Letters.Length - 1)
                {
                    _shiftKey = PanelUi.CreateButton(root, "Shift", "Shift", new Rect(0f, y, WideKey, Key), SmallFontSize, ToggleShift);
                    PanelUi.CreateButton(root, "Backspace", "Del", new Rect(Width - WideKey, y, WideKey, Key), SmallFontSize, RemoveLast);
                }
                y += Key + Gap;
            }
            _pageKey = PanelUi.CreateButton(root, "Symbols", "", new Rect(0f, y, WideKey, Key), SmallFontSize, TurnPage).gameObject;
            _pageLabel = _pageKey.GetComponentInChildren<TextMeshProUGUI>();
            _space = PanelUi.CreateButton(root, "Space", "", new Rect(WideKey + Gap, y, Width - 2f * (WideKey + Gap), Key), FontSize, () => Write(' ')).gameObject;
            PanelUi.CreateButton(root, "Clear", "Clear", new Rect(Width - WideKey, y, WideKey, Key), SmallFontSize, () => Set(""));
        }

        public GameObject Root { get; }
        public string Text { get; private set; } = "";

        public void Open(string text, int maxLength, bool numbers = false)
        {
            _maxLength = maxLength;
            _symbols = false;
            _numbers = numbers;
            Set(text.Length > maxLength ? text.Substring(0, maxLength) : text);
        }

        public void Write(char letter)
        {
            if (Text.Length < _maxLength)
                Set(Text + letter);
        }

        public void RemoveLast()
        {
            if (Text.Length > 0)
                Set(Text.Substring(0, Text.Length - 1));
        }

        void Set(string text)
        {
            Text = text;
            _line.text = text + "|";
            _shift = text.Length == 0;
            ShowKeys();
            Changed?.Invoke();
        }

        void ToggleShift()
        {
            _shift = !_shift;
            ShowKeys();
        }

        void TurnPage()
        {
            _symbols = !_symbols;
            ShowKeys();
        }

        char LetterAt(int row, int column)
        {
            char letter = (_numbers ? s_Numbers : _symbols ? s_Symbols : s_Letters)[row][column];
            return _shift ? char.ToUpperInvariant(letter) : letter;
        }

        void ShowKeys()
        {
            foreach ((TextMeshProUGUI label, int row, int column) in _keys)
            {
                char letter = LetterAt(row, column);
                label.text = letter.ToString();
                label.transform.parent.gameObject.SetActive(letter != ' ');
            }
            _pageKey.SetActive(!_numbers);
            _space.SetActive(!_numbers);
            _shiftKey.gameObject.SetActive(!_numbers);
            _pageLabel.text = _symbols ? "abc" : "#+ç";
            PanelUi.SetColor(_shiftKey, _shift ? PanelUi.AccentColor : PanelUi.ButtonColor);
        }
    }
}
