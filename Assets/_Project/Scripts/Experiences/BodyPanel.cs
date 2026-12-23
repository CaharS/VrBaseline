using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // Beside the mirror in the hub: which body the player has and in which colours. The mirror shows every change at
    // once, and the player's profile keeps it.
    public class BodyPanel : MonoBehaviour
    {
        const float Padding = 16f;
        const float Gap = 8f;
        const float TitleHeight = 40f;
        const float KindWidth = 146f;
        const float KindHeight = 56f;
        const int KindsPerRow = 3;
        const float LabelWidth = 104f;
        const float SwatchSize = 36f;
        const float ChosenFrame = 4f;
        const float ThinFrame = 1.5f;
        const float RowHeight = SwatchSize + 2f * ChosenFrame + 4f;
        const float Width = 2f * Padding + KindsPerRow * KindWidth + (KindsPerRow - 1) * Gap;

        static readonly Color SelectedColor = new Color(0.27f, 0.36f, 0.48f);
        static readonly Color FrameColor = new Color(0.42f, 0.45f, 0.5f);

        static readonly (BodyKind Kind, string Name)[] s_Kinds =
        {
            (BodyKind.FullBody, "Full body"),
            (BodyKind.Legless, "Legless"),
            (BodyKind.Armless, "Armless"),
            (BodyKind.HeadAndArms, "Head and arms"),
            (BodyKind.HandsOnly, "Hands only"),
        };

        // The first of each row is the one a new player starts with.
        static readonly Color32[] s_Shirts = Colors(new BodyLook().shirt, 0xB5443A, 0x4B8B5A, 0xE08A2E, 0x6E4E96, 0xE6E4DC, 0x6B737F, 0x26282D);
        static readonly Color32[] s_Trousers = Colors(new BodyLook().trousers, 0x2F4A73, 0x5C4430, 0x9A8B66, 0x55603F, 0x6E2D30, 0xA4A9B0, 0x1E1F23);
        static readonly Color32[] s_Heads = Colors(new BodyLook().head, 0xF2D0B0, 0xD9A374, 0xA56B43, 0x6B4530, 0x6DB56A, 0x5C9BD6, 0xD8DADF);

        [SerializeField] ExperienceSession _session;
        [SerializeField] PlayerBody _body;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Camera _camera;
        [SerializeField] float _metersPerUnit = 0.002f;

        readonly Button[] _kinds = new Button[s_Kinds.Length];
        Image[] _shirtFrames;
        Image[] _trousersFrames;
        Image[] _headFrames;

        void OnEnable()
        {
            if (_shirtFrames == null)
                Create();
            _pointer.SetInUse(this, true);
            _body.LookChanged += Show;
            Show();
        }

        void OnDisable()
        {
            _body.LookChanged -= Show;
            _pointer.SetInUse(this, false);
        }

        static Color32[] Colors(Color first, params int[] others)
        {
            var colors = new Color32[others.Length + 1];
            colors[0] = first;
            for (int i = 0; i < others.Length; i++)
                colors[i + 1] = new Color32((byte)(others[i] >> 16), (byte)(others[i] >> 8), (byte)others[i], 0xFF);
            return colors;
        }

        void Create()
        {
            int kindRows = (s_Kinds.Length + KindsPerRow - 1) / KindsPerRow;
            float colorsTop = Padding + TitleHeight + kindRows * (KindHeight + Gap) + 2f * Gap;
            RectTransform canvas = PanelUi.CreateCanvas(transform, new Vector2(Width, colorsTop + 3f * RowHeight + Padding), _metersPerUnit, _camera);
            TextMeshProUGUI title = PanelUi.CreateText(canvas, "Title", new Rect(Padding, Padding - 4f, Width - 2f * Padding, TitleHeight), 28f, TextAlignmentOptions.MidlineLeft);
            title.text = "Your body";
            title.fontStyle = FontStyles.Bold;

            for (int i = 0; i < s_Kinds.Length; i++)
            {
                BodyKind kind = s_Kinds[i].Kind;
                var area = new Rect(Padding + i % KindsPerRow * (KindWidth + Gap), Padding + TitleHeight + i / KindsPerRow * (KindHeight + Gap), KindWidth, KindHeight);
                _kinds[i] = PanelUi.CreateButton(canvas, s_Kinds[i].Name, s_Kinds[i].Name, area, 19f, () =>
                {
                    _body.Look.kind = kind;
                    Keep();
                });
            }
            _shirtFrames = CreateRow(canvas, "Shirt", colorsTop, s_Shirts, color => _body.Look.shirt = color);
            _trousersFrames = CreateRow(canvas, "Trousers", colorsTop + RowHeight, s_Trousers, color => _body.Look.trousers = color);
            _headFrames = CreateRow(canvas, "Head", colorsTop + 2f * RowHeight, s_Heads, color => _body.Look.head = color);
        }

        // Returns the frames around the colours, which show the chosen one.
        Image[] CreateRow(RectTransform canvas, string label, float top, Color32[] colors, System.Action<Color> choose)
        {
            PanelUi.CreateText(canvas, label, new Rect(Padding, top, LabelWidth, RowHeight), 20f, TextAlignmentOptions.MidlineLeft).text = label;
            var frames = new Image[colors.Length];
            float step = (Width - 2f * Padding - LabelWidth - SwatchSize - ChosenFrame) / (colors.Length - 1);
            float y = top + (RowHeight - SwatchSize) * 0.5f;
            for (int i = 0; i < colors.Length; i++)
            {
                Color color = colors[i];
                float x = Padding + LabelWidth + i * step;
                frames[i] = PanelUi.CreateRect(canvas, "Frame", new Rect(x, y, SwatchSize, SwatchSize)).gameObject.AddComponent<Image>();
                frames[i].raycastTarget = false;
                // Grows around its middle.
                frames[i].rectTransform.pivot = new Vector2(0.5f, 0.5f);
                frames[i].rectTransform.anchoredPosition = new Vector2(x + SwatchSize * 0.5f, -y - SwatchSize * 0.5f);
                Button swatch = PanelUi.CreateButton(canvas, label + " " + i, null, new Rect(x, y, SwatchSize, SwatchSize), 0f, () =>
                {
                    choose(color);
                    Keep();
                });
                PanelUi.SetColor(swatch, color);
            }
            return frames;
        }

        void Keep()
        {
            _body.SetLook(_body.Look);
            PlayerProfile profile = _session.Library.Profile;
            profile.body = _body.Look;
            profile.Save();
        }

        void Show()
        {
            BodyLook look = _body.Look;
            for (int i = 0; i < _kinds.Length; i++)
                PanelUi.SetColor(_kinds[i], s_Kinds[i].Kind == look.kind ? SelectedColor : PanelUi.ButtonColor);
            Mark(_shirtFrames, s_Shirts, look.shirt);
            Mark(_trousersFrames, s_Trousers, look.trousers);
            Mark(_headFrames, s_Heads, look.head);
        }

        static void Mark(Image[] frames, Color32[] colors, Color32 chosen)
        {
            for (int i = 0; i < frames.Length; i++)
            {
                bool isChosen = colors[i].r == chosen.r && colors[i].g == chosen.g && colors[i].b == chosen.b;
                frames[i].color = isChosen ? PanelUi.TextColor : FrameColor;
                // A thin edge around every colour, or the dark ones would vanish on the panel.
                frames[i].rectTransform.sizeDelta = Vector2.one * (SwatchSize + 2f * (isChosen ? ChosenFrame : ThinFrame));
            }
        }
    }
}
