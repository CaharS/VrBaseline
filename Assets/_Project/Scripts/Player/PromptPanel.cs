using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Opens in front of the player to ask something: a question with a few answers, or a name to type. Lives
    // under the rig, so it stays in front of whoever walks, flies or grows. One at a time, a new one replaces it.
    // What was pressed at the monitor is asked there.
    public class PromptPanel : MonoBehaviour
    {
        const float Padding = 16f;
        const float Gap = 10f;
        const float Width = KeyboardView.Width + 2f * Padding;
        const float MessageHeight = 64f;
        const float ButtonHeight = 56f;
        const float FontSize = 24f;
        const int MostAnswers = 3;
        const int MostDigits = 10;
        const float MetersPerUnit = 0.0009f;
        const float Ahead = 0.7f;
        const float Below = 0.22f;
        const float Closest = 0.4f;
        const float WallGap = 0.05f;
        const int WallLayers = 1;
        // A question comes along when the player turns or walks away from it.
        const float MostAside = 70f;
        const float Furthest = 1.5f;

        static readonly Color s_MainColor = new Color(0.18f, 0.45f, 0.3f);

        [SerializeField] PanelPointer _pointer;
        [SerializeField] Camera _camera;

        readonly Button[] _buttons = new Button[MostAnswers];
        readonly TextMeshProUGUI[] _labels = new TextMeshProUGUI[MostAnswers];
        readonly Action[] _actions = new Action[MostAnswers];
        // Every other panel within reach of the ray. Nothing on them can be pressed while a question is open.
        readonly List<TrackedDeviceGraphicRaycaster> _held = new List<TrackedDeviceGraphicRaycaster>();
        RectTransform _canvas;
        Transform _world;
        Vector3 _worldScale;
        // Where it is open right now, if that is on a screen.
        RectTransform _screen;
        int _answers;
        TextMeshProUGUI _message;
        KeyboardView _keyboard;
        // Whether what is typed can be accepted.
        Predicate<string> _isAnswer;

        public bool IsOpen => _canvas != null && _canvas.gameObject.activeSelf;
        public bool WantsText => IsOpen && _keyboard.Root.activeSelf;

        // The place on a screen for the next question. Null for the space in front of the player.
        public RectTransform Screen { get; set; }

        void OnDisable() => Close();

        // The first answer is the one that stands out. An answer without an action only closes the panel.
        public void Ask(string message, params (string Label, Action Action)[] answers) => Open(message, false, answers);

        // Of the question that is open now.
        public void SetMessage(string message)
        {
            if (_message != null)
                _message.text = message;
        }

        // For questions that wait while the player moves about.
        public void ComeAlong()
        {
            Vector3 way = transform.position - _camera.transform.position;
            Vector3 look = PlayerSeating.Ahead(_camera.transform.rotation) * Vector3.forward;
            way.y = 0f;
            if (IsOpen && _screen == null && (way.magnitude > Furthest * transform.parent.lossyScale.x || Vector3.Angle(way, look) > MostAside))
                PlaceInFront();
        }

        // Never answers with an empty text, unless that is allowed.
        public void AskForText(string message, string text, int maxLength, string accept, Action<string> onText, bool canBeEmpty = false)
        {
            Open(message, true, (accept, () => onText(_keyboard.Text.Trim())), ("Cancel", null));
            _isAnswer = typed => canBeEmpty || typed.Length > 0;
            _keyboard.Open(text, maxLength);
        }

        public void AskForNumber(string message, string number, string accept, Action<double> onNumber)
        {
            Open(message, true, (accept, () =>
            {
                if (TryParse(_keyboard.Text, out double typed))
                    onNumber(typed);
            }), ("Cancel", null));
            _isAnswer = typed => TryParse(typed, out _);
            _keyboard.Open(number, MostDigits, true);
        }

        static bool TryParse(string text, out double number) =>
            double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number);

        // From a real keyboard.
        public void Type(char letter)
        {
            if (WantsText)
                _keyboard.Write(letter);
        }

        public void Erase()
        {
            if (WantsText)
                _keyboard.RemoveLast();
        }

        // The answer that stands out.
        public void Accept()
        {
            if (IsOpen && _buttons[0].interactable)
                Answer(0);
        }

        // The last one, which changes nothing.
        public void Cancel()
        {
            if (IsOpen)
                Answer(_answers - 1);
        }

        public void Close()
        {
            if (_canvas != null)
                _canvas.gameObject.SetActive(false);
            if (_screen != null)
                _screen.gameObject.SetActive(false);
            _screen = null;
            FreeOthers();
            if (_pointer == null || !_pointer.HasQuestion)
                return;
            _pointer.HasQuestion = false;
            _pointer.SetInUse(this, false);
        }

        void Open(string message, bool withKeyboard, params (string Label, Action Action)[] answers)
        {
            if (_canvas == null)
                Create();
            Close();
            _answers = answers.Length;
            _message.text = message;
            _keyboard.Root.SetActive(withKeyboard);

            float y = Padding + MessageHeight + Gap + (withKeyboard ? KeyboardView.Height + Gap : 0f);
            float width = (Width - 2f * Padding - (answers.Length - 1) * Gap) / answers.Length;
            for (int i = 0; i < MostAnswers; i++)
            {
                bool used = i < answers.Length;
                _buttons[i].gameObject.SetActive(used);
                if (!used)
                    continue;
                _actions[i] = answers[i].Action;
                _labels[i].text = answers[i].Label;
                _buttons[i].interactable = true;
                var rect = (RectTransform)_buttons[i].transform;
                rect.anchoredPosition = new Vector2(Padding + i * (width + Gap), -y);
                rect.sizeDelta = new Vector2(width, ButtonHeight);
                _labels[i].rectTransform.sizeDelta = rect.sizeDelta;
            }
            _canvas.sizeDelta = new Vector2(Width, y + ButtonHeight + Padding);
            _screen = Screen;
            _canvas.SetParent(_screen != null ? _screen : _world, false);
            _canvas.localScale = _screen != null ? Vector3.one : _worldScale;
            _canvas.gameObject.SetActive(true);
            if (_screen != null)
            {
                // It lies over everything else there. In the headset nothing is asked.
                _screen.gameObject.SetActive(true);
                return;
            }
            HoldOthers();
            _pointer.HasQuestion = true;
            _pointer.SetInUse(this, true);
            PlaceInFront();
        }

        void HoldOthers()
        {
            foreach (TrackedDeviceGraphicRaycaster panel in FindObjectsByType<TrackedDeviceGraphicRaycaster>(FindObjectsSortMode.None))
            {
                if (!panel.enabled || panel.transform.IsChildOf(transform))
                    continue;
                panel.enabled = false;
                _held.Add(panel);
            }
        }

        void FreeOthers()
        {
            for (int i = 0; i < _held.Count; i++)
            {
                if (_held[i] != null)
                    _held[i].enabled = true;
            }
            _held.Clear();
        }

        void Create()
        {
            _canvas = PanelUi.CreateCanvas(transform, new Vector2(Width, 100f), MetersPerUnit, _camera);
            _world = _canvas.parent;
            _worldScale = _canvas.localScale;
            _message = PanelUi.CreateText(_canvas, "Message", new Rect(Padding, Padding, Width - 2f * Padding, MessageHeight), FontSize, TextAlignmentOptions.Center);
            _message.textWrappingMode = TextWrappingModes.Normal;
            _message.overflowMode = TextOverflowModes.Ellipsis;
            _keyboard = new KeyboardView(_canvas, new Vector2(Padding, Padding + MessageHeight + Gap));
            _keyboard.Changed += () => _buttons[0].interactable = _isAnswer(_keyboard.Text.Trim());
            for (int i = 0; i < MostAnswers; i++)
            {
                int index = i;
                _buttons[i] = PanelUi.CreateButton(_canvas, "Answer " + i, "", new Rect(0f, 0f, 1f, ButtonHeight), FontSize, () => Answer(index));
                _labels[i] = _buttons[i].GetComponentInChildren<TextMeshProUGUI>();
            }
            PanelUi.SetColor(_buttons[0], s_MainColor);
        }

        void Answer(int index)
        {
            Close();
            _actions[index]?.Invoke();
        }

        // Closer and just as much smaller when something is in the way, so it looks the same.
        void PlaceInFront()
        {
            Transform eye = _camera.transform;
            float scale = transform.parent.lossyScale.x;
            Vector3 look = eye.forward;
            look.y = 0f;
            look = look.sqrMagnitude > 0.01f ? look.normalized : Vector3.ProjectOnPlane(eye.up, Vector3.up).normalized;
            Vector3 offset = (look * Ahead + Vector3.down * Below) * scale;
            float distance = offset.magnitude;
            float share = Physics.Raycast(eye.position, offset, out RaycastHit hit, distance + WallGap * scale, WallLayers, QueryTriggerInteraction.Ignore)
                ? Mathf.Clamp((hit.distance - WallGap * scale) / distance, Closest, 1f)
                : 1f;
            transform.SetPositionAndRotation(eye.position + offset * share, Quaternion.LookRotation(offset));
            transform.localScale = Vector3.one * share;
        }
    }
}
