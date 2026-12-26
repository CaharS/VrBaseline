using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace VrBaseline.Core
{
    // Building blocks and colours shared by every panel. Positions run right and down from the
    // panel's top left corner.
    public static class PanelUi
    {
        public static readonly Color PanelColor = new Color(0.08f, 0.09f, 0.11f, 0.94f);
        public static readonly Color TextColor = new Color(0.92f, 0.93f, 0.95f);
        public static readonly Color DimTextColor = new Color(0.62f, 0.65f, 0.7f);
        public static readonly Color ButtonColor = new Color(0.2f, 0.22f, 0.26f);
        public static readonly Color AccentColor = new Color(0.95f, 0.55f, 0.15f);
        public static readonly Color ValueColor = new Color(0.13f, 0.15f, 0.18f);

        // Unity gives up on inverting a matrix that shrinks as much as the panels of a very small player, and then their
        // words disappear. So the canvas itself is this much coarser than what is on it.
        const float CanvasUnits = 100f;

        // Returns what everything on the panel belongs to. Under a place on a screen it needs no canvas of its own.
        public static RectTransform CreateCanvas(Transform parent, Vector2 size, float metersPerUnit, Camera eventCamera)
        {
            if (parent is RectTransform place)
                return CreateContent(place, size, 1f);
            var canvasObject = new GameObject("Canvas", typeof(RectTransform));
            canvasObject.layer = parent.gameObject.layer;
            var rect = (RectTransform)canvasObject.transform;
            rect.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = eventCamera;
            canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            rect.sizeDelta = size / CanvasUnits;
            rect.localScale = Vector3.one * (metersPerUnit * CanvasUnits);

            return CreateContent(rect, size, CanvasUnits);
        }

        static RectTransform CreateContent(RectTransform parent, Vector2 size, float canvasUnits)
        {
            var content = new GameObject("Content", typeof(RectTransform));
            content.layer = parent.gameObject.layer;
            var rect = (RectTransform)content.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.localScale = Vector3.one / canvasUnits;
            content.AddComponent<Image>().color = PanelColor;
            return rect;
        }

        public static Button CreateButton(RectTransform parent, string name, string label, Rect area, float fontSize, UnityAction onClick)
        {
            RectTransform rect = CreateRect(parent, name, area);
            Image image = rect.gameObject.AddComponent<Image>();
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            SetColor(button, ButtonColor);
            button.onClick.AddListener(onClick);
            if (label != null)
                CreateText(rect, "Text", new Rect(0f, 0f, area.width, area.height), fontSize, TextAlignmentOptions.Center).text = label;
            return button;
        }

        public static void SetColor(Button button, Color normal)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = normal;
            colors.highlightedColor = Color.Lerp(normal, Color.white, 0.18f);
            colors.selectedColor = normal;
            colors.pressedColor = AccentColor;
            colors.disabledColor = ValueColor;
            colors.fadeDuration = 0.05f;
            button.colors = colors;
        }

        public static TextMeshProUGUI CreateText(RectTransform parent, string name, Rect area, float fontSize, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(parent, name, area);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = TextColor;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            // Names and descriptions come from other people's files: their tags are text, not formatting.
            text.richText = false;
            text.raycastTarget = false;
            return text;
        }

        public static RectTransform CreateRect(RectTransform parent, string name, Rect area)
        {
            var target = new GameObject(name, typeof(RectTransform));
            target.layer = parent.gameObject.layer;
            var rect = (RectTransform)target.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(area.x, -area.y);
            rect.sizeDelta = new Vector2(area.width, area.height);
            return rect;
        }
    }
}
