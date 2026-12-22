using TMPro;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // Written words, centred on the object and read from the side its forward direction points to.
    [CatalogBehaviour("text", typeof(TextSettings))]
    public class TextLabel : MonoBehaviour, ICatalogBehaviour, IStillBehaviour
    {
        const int MaxLength = 1000;
        const float UnitsPerMetre = 10f;
        // Letters lower than this share of the view cannot be read in the headset and are not drawn.
        const float SmallestReadable = 0.004f;

        TextMeshPro _text;
        LODGroup _visibility;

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
            string text = label.text ?? "";
            _text.text = text.Length > MaxLength ? text.Substring(0, MaxLength) : text;
            _text.fontSize = Mathf.Max(0.01f, label.size) * UnitsPerMetre;
            _text.fontStyle = label.bold ? FontStyles.Bold : FontStyles.Normal;
            _text.color = label.color;
            _visibility.size = Mathf.Max(0.01f, label.size);
            _text.rectTransform.sizeDelta = new Vector2(Mathf.Max(0.1f, label.width), 0f);
        }
    }
}
