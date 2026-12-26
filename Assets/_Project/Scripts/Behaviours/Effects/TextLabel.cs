using TMPro;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // Written words, centred on the object and read from the side its forward direction points to.
    [CatalogBehaviour("text", typeof(TextSettings), Description = "Shows written words.")]
    public class TextLabel : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour, IEditVisual
    {
        const int MaxLength = 1000;
        const string NumberMark = "#";
        const float UnitsPerMetre = 10f;
        // Letters lower than this share of the view cannot be read in the headset and are not drawn.
        internal const float SmallestReadable = 0.004f;

        TextMeshPro _text;
        LODGroup _visibility;
        string _words = "";
        NumberStyle _style;
        GameValue _value;
        // Null until there is one to show. In the smallest unit that is written.
        int? _number;

        public void CollectPorts(PortMap ports) => ports.Input("number", SetNumber, "shows a number");

        void OnEnable()
        {
            if (_value == null)
                return;
            _value.Changed += SetNumber;
            SetNumber(_value.Value);
        }

        void OnDisable()
        {
            if (_value != null)
                _value.Changed -= SetNumber;
        }

        // Other words than it was made with.
        public void Say(string words)
        {
            _words = words.Length > MaxLength ? words.Substring(0, MaxLength) : words;
            Show();
        }

        void SetNumber(float value)
        {
            int number = InUnits(value, _style);
            if (number == _number)
                return;
            _number = number;
            Show();
        }

        void Show()
        {
            if (_text == null)
                return;
            if (!_number.HasValue)
                _text.text = _words;
            else if (_value != null && !_words.Contains(NumberMark))
                _text.text = _words + " " + Write(_number.Value, _style);
            else
                _text.text = _words.Replace(NumberMark, Write(_number.Value, _style));
        }

        // A clock only shows the seconds that are over.
        internal static int InUnits(float value, NumberStyle style)
        {
            switch (style)
            {
                case NumberStyle.Tenths:
                    return Mathf.RoundToInt(value * 10f);
                case NumberStyle.ExactTime:
                    return Mathf.FloorToInt(value * 10f + 0.001f);
                case NumberStyle.Time:
                    return Mathf.FloorToInt(value + 0.001f);
                default:
                    return Mathf.RoundToInt(value);
            }
        }

        internal static string Write(int units, NumberStyle style)
        {
            string sign = units < 0 ? "-" : "";
            int size = Mathf.Abs(units);
            switch (style)
            {
                case NumberStyle.Tenths:
                    return $"{sign}{size / 10}.{size % 10}";
                case NumberStyle.Time:
                    return $"{sign}{size / 60}:{size % 60:00}";
                case NumberStyle.ExactTime:
                    return $"{sign}{size / 600}:{size / 10 % 60:00}.{size % 10}";
                default:
                    return units.ToString();
            }
        }

        public void Configure(object settings)
        {
            var label = (TextSettings)settings;
            if (_text == null)
            {
                var target = new GameObject("Text", typeof(RectTransform));
                target.transform.SetParent(transform, false);
                // TextMeshPro is read from its back.
                target.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                _text = target.AddComponent<TextMeshPro>();
                _text.alignment = TextAlignmentOptions.Center;
                _text.textWrappingMode = TextWrappingModes.Normal;
                _text.overflowMode = TextOverflowModes.Overflow;
                _text.richText = false;
                _visibility = target.AddComponent<LODGroup>();
                _visibility.SetLODs(new[] { new LOD(SmallestReadable * QualitySettings.lodBias, new Renderer[] { _text.renderer }) });
            }
            bool listens = _value != null && isActiveAndEnabled;
            if (listens)
                OnDisable();
            _value = string.IsNullOrEmpty(label.value) ? null : GameValues.Get(label.value);
            _style = label.number;
            _number = null;
            Say(label.text ?? "");
            if (_value != null && isActiveAndEnabled)
                OnEnable();
            _text.fontSize = Mathf.Max(0.01f, label.size) * UnitsPerMetre;
            _text.fontStyle = label.bold ? FontStyles.Bold : FontStyles.Normal;
            _text.color = label.color;
            _visibility.size = Mathf.Max(0.01f, label.size);
            _text.rectTransform.sizeDelta = new Vector2(Mathf.Max(0.1f, label.width), 0f);
        }
    }
}
