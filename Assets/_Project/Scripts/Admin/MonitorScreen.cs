using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Authoring;
using VrBaseline.Core;

namespace VrBaseline.Admin
{
    // What lies over the picture on the monitor: a strip along the top, the tools down the left side, the settings
    // on the right and questions in the middle.
    public sealed class MonitorScreen
    {
        const float Gap = 8f;
        const float ColumnWidth = 420f;
        const float KeysWidth = 400f;
        const float KeysHeight = 300f;
        const float KeysFontSize = 16f;
        const float HintWidth = 260f;
        const float HintHeight = 32f;
        // Over anything a game could draw itself.
        const int SortingOrder = 100;

        static readonly Color s_BehindQuestion = new Color(0f, 0f, 0f, 0.45f);

        const string Keys = "Right button: look around\nwith it W A S D, Q E: fly (Shift: faster)\nMiddle button: slide the view\nAlt + left button: around the middle\n"
                            + "Wheel: closer, farther\nF: look at the selection\n\nClick: select (Ctrl: several)\nDrag: move (Shift: up and down, wheel: turn)\nCtrl+Z, Ctrl+Y: undo, redo\n"
                            + "Ctrl+D: copy    Delete: delete\n[ and ]: finer, coarser steps\nCtrl+S: save    F5: play or edit    F1: headset";

        static readonly float s_ToolsTop = Gap * 2f + MonitorStripView.Height;
        static readonly float s_PanelTop = s_ToolsTop + EditBarView.Height + Gap;
        // As many units high as the tools need, however large the window is.
        static readonly float s_Height = s_PanelTop + Mathf.Max(PropertyPanelView.Height, ShelfPanelView.Height) + Gap;

        readonly Canvas _canvas;
        readonly GameObject _desk;
        readonly RectTransform _tools;
        readonly GameObject _keys;
        readonly GameObject _hint;
        readonly RawImage _picture;

        public MonitorScreen(Transform parent, MonitorStripView.Actions actions)
        {
            var root = new GameObject("Monitor Screen", typeof(RectTransform)) { layer = LayerMask.NameToLayer("UI") };
            root.transform.SetParent(parent, false);
            _canvas = root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = SortingOrder;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(s_Height * 16f / 9f, s_Height);
            scaler.matchWidthOrHeight = 1f;
            root.AddComponent<GraphicRaycaster>();
            var all = (RectTransform)root.transform;

            RectTransform desk = Fill(all, "Desk");
            _desk = desk.gameObject;
            _picture = Fill(desk, "Picture").gameObject.AddComponent<RawImage>();
            _picture.raycastTarget = false;
            _picture.gameObject.SetActive(false);
            Strip = new MonitorStripView(Corner(desk, "Strip", 0f, Gap, Gap, new Vector2(MonitorStripView.Width, MonitorStripView.Height)), actions);
            Settings = Corner(desk, "Settings", 1f, Gap, s_ToolsTop, new Vector2(SettingsPanelView.Width, SettingsPages.Height));

            RectTransform keys = Corner(desk, "Keys", 1f, Gap, s_ToolsTop, new Vector2(KeysWidth, KeysHeight));
            keys.gameObject.AddComponent<Image>().color = PanelUi.PanelColor;
            PanelUi.CreateText(keys, "Text", new Rect(Gap * 2f, Gap, KeysWidth - Gap * 3f, KeysHeight - Gap * 2f), KeysFontSize, TextAlignmentOptions.MidlineLeft).text = Keys;
            _keys = keys.gameObject;
            _keys.SetActive(false);

            _tools = Fill(desk, "Tools");
            Question = Fill(desk, "Question");
            Question.gameObject.AddComponent<Image>().color = s_BehindQuestion;
            Question.gameObject.SetActive(false);

            RectTransform hint = Corner(all, "Hint", 0f, Gap, Gap, new Vector2(HintWidth, HintHeight));
            hint.gameObject.AddComponent<Image>().color = PanelUi.PanelColor;
            PanelUi.CreateText(hint, "Text", new Rect(0f, 0f, HintWidth, HintHeight), KeysFontSize, TextAlignmentOptions.Center).text = "F1: edit and watch from here";
            _hint = hint.gameObject;
        }

        public MonitorStripView Strip { get; }
        public RectTransform Settings { get; }
        // Fills the screen while something is asked.
        public RectTransform Question { get; }

        public bool ShowsKeys
        {
            get => _keys.activeSelf;
            set => _keys.SetActive(value);
        }

        public Transform CreateBar() => Corner(_tools, "Bar", 0f, Gap, s_ToolsTop, new Vector2(ColumnWidth, EditBarView.Height));

        // Under the bar, all in the same place.
        public Transform CreatePanel(string name, float height) => Corner(_tools, name, 0f, Gap, s_PanelTop, new Vector2(ColumnWidth, height));

        // Off, there is at most the hint, and without it nothing at all.
        public void Show(bool desk, bool hint)
        {
            _desk.SetActive(desk);
            _hint.SetActive(hint && !desk);
            _canvas.enabled = desk || hint;
        }

        // Null while the camera draws straight to the screen.
        public void ShowPicture(Texture picture)
        {
            _picture.texture = picture;
            _picture.gameObject.SetActive(picture != null);
        }

        static RectTransform Fill(RectTransform parent, string name)
        {
            RectTransform rect = Create(parent, name);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            return rect;
        }

        // side: 0 is left and 1 is right.
        static RectTransform Corner(RectTransform parent, string name, float side, float aside, float down, Vector2 size)
        {
            RectTransform rect = Create(parent, name);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(side, 1f);
            rect.anchoredPosition = new Vector2(side > 0f ? -aside : aside, -down);
            rect.sizeDelta = size;
            return rect;
        }

        static RectTransform Create(RectTransform parent, string name)
        {
            var target = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform)target.transform;
            rect.SetParent(parent, false);
            return rect;
        }
    }
}
