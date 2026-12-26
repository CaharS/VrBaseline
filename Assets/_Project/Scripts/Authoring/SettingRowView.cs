using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // One setting on a panel: its name, its value and the buttons that change it.
    public sealed class SettingRowView
    {
        const float Gap = 2f;

        readonly RectTransform _root;
        readonly TextMeshProUGUI _label;
        readonly Button _valueButton;
        readonly ValueTurn _turn;
        readonly TextMeshProUGUI _value;
        readonly GameObject _decrease;
        readonly GameObject _increase;
        readonly GameObject _clear;
        readonly float _buttonWidth;
        readonly float _valueWidth;
        readonly float _controls;
        // Numbers can be typed, and their buttons work for as long as they are held.
        readonly bool _detailed;
        SettingKind _kind;

        public SettingRowView(RectTransform parent, string name, Rect area, float buttonWidth, float valueWidth, float fontSize, bool detailed,
            Action<int> onStep, Action onValue, IPanelPointer pointer, IValueTurner turner, int place, Action onClear = null, Action onHover = null)
        {
            _detailed = detailed;
            _buttonWidth = buttonWidth;
            _valueWidth = valueWidth;
            _root = PanelUi.CreateRect(parent, name, area);
            if (onHover != null)
            {
                // Something for the ray to hit between the buttons.
                _root.gameObject.AddComponent<Image>().color = Color.clear;
                _root.gameObject.AddComponent<PointerHover>().Entered += onHover;
            }
            _controls = area.width - buttonWidth * 2f - valueWidth - 2f * Gap;
            _label = PanelUi.CreateText(_root, "Label", new Rect(4f, 0f, _controls - 8f, area.height), fontSize, TextAlignmentOptions.MidlineLeft);
            _decrease = CreateStep("Decrease", "-", _controls, area.height, fontSize, () => onStep(-1));
            _valueButton = PanelUi.CreateButton(_root, "Value", string.Empty, new Rect(_controls + buttonWidth + Gap, 0f, valueWidth, area.height), fontSize, () =>
            {
                bool turned = _turn.enabled && _turn.WasTurned;
                if (!turned && (_detailed || _kind != SettingKind.Number))
                    onValue();
            });
            _turn = ValueTurn.Add(_valueButton.gameObject, pointer, turner, place);
            _value = _valueButton.GetComponentInChildren<TextMeshProUGUI>();
            _value.overflowMode = TextOverflowModes.Ellipsis;
            float last = area.width - buttonWidth;
            _increase = CreateStep("Increase", "+", last, area.height, fontSize, () => onStep(1));
            if (onClear != null)
                _clear = PanelUi.CreateButton(_root, "Clear", "x", new Rect(last, 0f, buttonWidth, area.height), fontSize, () => onClear()).gameObject;
        }

        GameObject CreateStep(string name, string label, float x, float height, float fontSize, Action onStep)
        {
            Button button = PanelUi.CreateButton(_root, name, label, new Rect(x, 0f, _buttonWidth, height), fontSize, () =>
            {
                if (!_detailed)
                    onStep();
            });
            if (_detailed)
                button.gameObject.AddComponent<RepeatButton>().Pressed += onStep;
            return button.gameObject;
        }

        // Another setting than before. A button that is still held down does not work on this one.
        public void Show(SettingField field, object settings)
        {
            Hide();
            _kind = field.Kind;
            _root.gameObject.SetActive(true);
            _label.text = field.Label;

            bool steps = field.Kind == SettingKind.Choice || field.Kind == SettingKind.Number;
            bool clears = field.Kind == SettingKind.Template && _clear != null;
            _decrease.SetActive(steps);
            _increase.SetActive(steps);
            _clear?.SetActive(clears);
            _turn.enabled = steps || _detailed && (field.Kind == SettingKind.Word || field.Kind == SettingKind.Template);
            _valueButton.interactable = _detailed || steps || field.Kind == SettingKind.Toggle;

            // What has no buttons beside it takes their place, but for the short words of a toggle.
            bool wide = !steps && field.Kind != SettingKind.Toggle;
            var rect = (RectTransform)_valueButton.transform;
            rect.anchoredPosition = new Vector2(wide ? _controls : _controls + _buttonWidth + Gap, 0f);
            float width = !wide ? _valueWidth : _valueWidth + (_buttonWidth + Gap) * (clears ? 1f : 2f);
            rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
            _value.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            _value.rectTransform.sizeDelta = new Vector2(width - 8f, rect.sizeDelta.y);
            Refresh(field, settings);
        }

        public void Refresh(SettingField field, object settings)
        {
            _value.text = field.Format(settings);
            Color color = PanelUi.ButtonColor;
            if (field.Kind == SettingKind.Color)
            {
                color = (Color)field.GetValue(settings);
                color.a = 1f;
            }
            PanelUi.SetColor(_valueButton, color);
        }

        public void Hide() => _root.gameObject.SetActive(false);
    }
}
