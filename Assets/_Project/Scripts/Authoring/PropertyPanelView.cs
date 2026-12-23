using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The property panel above the edit bar: a header, tabs or a line of text, and one of four bodies: settings,
    // behaviours, a list to pick from, or colours. Below is a line about whatever is pointed at.
    public sealed class PropertyPanelView
    {
        // What the player pressed. Places count from the top left of the page.
        public sealed class Actions
        {
            public Action Back;
            public Action PickPart;
            public Action<int> Tab;
            public Action Extra;
            public Action<int> Page;
            public Action<int, int> Step;
            public Action<int> Value;
            public Action<int> Clear;
            public Action<int> Open;
            public Action<int> Switch;
            public Action<int> Remove;
            public Action<int> Choose;
            public Action<Color> Color;
            public Action<int> Opacity;
            // Over a setting, a behaviour or a choice, whichever is shown.
            public Action<int> Hover;
        }

        public const int RowsPerPage = 9;
        // The last row adds one.
        public const int BehavioursPerPage = RowsPerPage - 1;
        public const int ChoicesPerPage = RowsPerPage * ChoiceColumns;
        public const int MostTabs = 4;
        // Where the opacity is for whoever turns it; it has no place on the page.
        public const int OpacityPlace = -1;
        const int ChoiceColumns = 2;
        const float Width = 400f;
        const float Padding = 8f;
        const float Gap = 4f;
        const float HeaderHeight = 36f;
        const float RowHeight = 34f;
        const float RowGap = 3f;
        const float FooterHeight = 40f;
        const float BackWidth = 60f;
        const float PartWidth = 170f;
        const float ExtraWidth = 110f;
        const float StepWidth = 34f;
        const float ValueWidth = 124f;
        const float SwitchWidth = 60f;
        const float Inner = Width - 2f * Padding;
        const float BodyTop = Padding + 2f * (HeaderHeight + Gap);
        const float FontSize = 15f;
        const float SmallFontSize = 12.5f;
        const int ColorColumns = 9;
        const float ColorSize = (Inner - (ColorColumns - 1) * Gap) / ColorColumns;
        public const float Height = BodyTop + RowsPerPage * (RowHeight + RowGap) + Gap + FooterHeight + Padding;

        static readonly float[] s_Hues = { 0f, 0.07f, 0.14f, 0.3f, 0.48f, 0.58f, 0.75f, 0.9f };
        // Saturation and value from top to bottom, with a grey beside each.
        static readonly Vector3[] s_Shades =
        {
            new Vector3(0.25f, 1f, 1f), new Vector3(0.5f, 1f, 0.85f), new Vector3(0.8f, 0.95f, 0.68f), new Vector3(0.9f, 0.72f, 0.5f),
            new Vector3(0.85f, 0.45f, 0.35f), new Vector3(0.4f, 0.7f, 0.2f), new Vector3(0.4f, 0.4f, 0.08f),
        };

        readonly TextMeshProUGUI _title;
        readonly GameObject _back;
        readonly GameObject _part;
        readonly TextMeshProUGUI _partLabel;
        readonly Button[] _tabs = new Button[MostTabs];
        readonly TextMeshProUGUI[] _tabLabels = new TextMeshProUGUI[MostTabs];
        readonly TextMeshProUGUI _heading;
        readonly GameObject _extra;
        readonly TextMeshProUGUI _extraLabel;
        readonly GameObject _previous;
        readonly GameObject _next;
        readonly TextMeshProUGUI _description;
        readonly TextMeshProUGUI _empty;

        readonly SettingRowView[] _rows = new SettingRowView[RowsPerPage];
        readonly GameObject[] _behaviours = new GameObject[BehavioursPerPage];
        readonly Button[] _names = new Button[BehavioursPerPage];
        readonly TextMeshProUGUI[] _nameLabels = new TextMeshProUGUI[BehavioursPerPage];
        readonly Button[] _switches = new Button[BehavioursPerPage];
        readonly TextMeshProUGUI[] _switchLabels = new TextMeshProUGUI[BehavioursPerPage];
        readonly GameObject[] _removes = new GameObject[BehavioursPerPage];
        readonly GameObject _add;
        readonly Button[] _choices = new Button[ChoicesPerPage];
        readonly TextMeshProUGUI[] _choiceLabels = new TextMeshProUGUI[ChoicesPerPage];
        readonly GameObject _colors;
        readonly Image _color;
        readonly GameObject _opacity;
        readonly TextMeshProUGUI _opacityLabel;

        public PropertyPanelView(Transform parent, float metersPerUnit, Camera eventCamera, PanelPointer pointer, IValueTurner turner, Actions actions)
        {
            RectTransform canvas = PanelUi.CreateCanvas(parent, new Vector2(Width, Height), metersPerUnit, eventCamera);
            Root = canvas.gameObject;

            _back = PanelUi.CreateButton(canvas, "Back", "Back", new Rect(Padding, Padding, BackWidth, HeaderHeight), FontSize, () => actions.Back()).gameObject;
            _title = PanelUi.CreateText(canvas, "Title", new Rect(Padding, Padding, 1f, HeaderHeight), FontSize + 1f, TextAlignmentOptions.MidlineLeft);
            _title.fontStyle = FontStyles.Bold;
            _title.overflowMode = TextOverflowModes.Ellipsis;
            Button part = PanelUi.CreateButton(canvas, "Part", "", new Rect(Width - Padding - PartWidth, Padding, PartWidth, HeaderHeight), FontSize, () => actions.PickPart());
            _part = part.gameObject;
            _partLabel = part.GetComponentInChildren<TextMeshProUGUI>();
            _partLabel.overflowMode = TextOverflowModes.Ellipsis;

            float y = Padding + HeaderHeight + Gap;
            for (int i = 0; i < MostTabs; i++)
            {
                int index = i;
                _tabs[i] = PanelUi.CreateButton(canvas, "Tab " + i, "", new Rect(Padding, y, 1f, HeaderHeight), FontSize, () => actions.Tab(index));
                _tabLabels[i] = _tabs[i].GetComponentInChildren<TextMeshProUGUI>();
            }
            _heading = PanelUi.CreateText(canvas, "Heading", new Rect(Padding + 4f, y, Inner - ExtraWidth - 12f, HeaderHeight), FontSize, TextAlignmentOptions.MidlineLeft);
            _heading.overflowMode = TextOverflowModes.Ellipsis;
            _extra = PanelUi.CreateButton(canvas, "Extra", "", new Rect(Width - Padding - ExtraWidth, y, ExtraWidth, HeaderHeight), FontSize, () => actions.Extra()).gameObject;
            _extraLabel = _extra.GetComponentInChildren<TextMeshProUGUI>();

            for (int i = 0; i < RowsPerPage; i++)
            {
                int index = i;
                var area = new Rect(Padding, BodyTop + i * (RowHeight + RowGap), Inner, RowHeight);
                _rows[i] = new SettingRowView(canvas, "Row " + i, area, StepWidth, ValueWidth, FontSize, true,
                    direction => actions.Step(index, direction), () => actions.Value(index), pointer, turner, index, () => actions.Clear(index), () => actions.Hover(index));
                if (i < BehavioursPerPage)
                    CreateBehaviour(canvas, i, area, actions);
                else
                    _add = PanelUi.CreateButton(canvas, "Add behaviour", "Add behaviour", area, FontSize, () => actions.Extra()).gameObject;
            }
            float choiceWidth = (Inner - Gap) / ChoiceColumns;
            for (int i = 0; i < ChoicesPerPage; i++)
            {
                int index = i;
                _choices[i] = PanelUi.CreateButton(canvas, "Choice " + i, "", new Rect(Padding + i % ChoiceColumns * (choiceWidth + Gap),
                    BodyTop + i / ChoiceColumns * (RowHeight + RowGap), choiceWidth, RowHeight), FontSize, () => actions.Choose(index));
                _choiceLabels[i] = _choices[i].GetComponentInChildren<TextMeshProUGUI>();
                _choiceLabels[i].overflowMode = TextOverflowModes.Ellipsis;
                _choices[i].gameObject.AddComponent<PointerHover>().Entered += () => actions.Hover(index);
            }

            RectTransform colors = PanelUi.CreateRect(canvas, "Colors", new Rect(Padding, BodyTop, Inner, RowsPerPage * (RowHeight + RowGap)));
            _colors = colors.gameObject;
            for (int row = 0; row < s_Shades.Length; row++)
            {
                for (int column = 0; column < ColorColumns; column++)
                {
                    Vector3 shade = s_Shades[row];
                    Color color = column == 0 ? new Color(shade.z, shade.z, shade.z) : Color.HSVToRGB(s_Hues[column - 1], shade.x, shade.y);
                    Button swatch = PanelUi.CreateButton(colors, $"Color {row} {column}", null,
                        new Rect(column * (ColorSize + Gap), row * (ColorSize + Gap), ColorSize, ColorSize), FontSize, () => actions.Color(color));
                    PanelUi.SetColor(swatch, color);
                }
            }
            float bottom = s_Shades.Length * (ColorSize + Gap);
            _color = PanelUi.CreateRect(colors, "Color", new Rect(0f, bottom, 2f * ColorSize + Gap, RowHeight)).gameObject.AddComponent<Image>();
            _color.raycastTarget = false;
            RectTransform opacity = PanelUi.CreateRect(colors, "Opacity", new Rect(Inner - 240f, bottom, 240f, RowHeight));
            _opacity = opacity.gameObject;
            PanelUi.CreateButton(opacity, "Less", "-", new Rect(0f, 0f, StepWidth, RowHeight), FontSize, () => { }).gameObject.AddComponent<RepeatButton>().Pressed += () => actions.Opacity(-1);
            Button opacityValue = PanelUi.CreateButton(opacity, "Value", "", new Rect(StepWidth + Gap, 0f, 240f - 2f * (StepWidth + Gap), RowHeight), FontSize, () => { });
            _opacityLabel = opacityValue.GetComponentInChildren<TextMeshProUGUI>();
            ValueTurn.Add(opacityValue.gameObject, pointer, turner, OpacityPlace);
            PanelUi.CreateButton(opacity, "More", "+", new Rect(240f - StepWidth, 0f, StepWidth, RowHeight), FontSize, () => { }).gameObject.AddComponent<RepeatButton>().Pressed += () => actions.Opacity(1);

            _empty = PanelUi.CreateText(canvas, "Empty", new Rect(Padding, BodyTop, Inner, 3f * RowHeight), FontSize, TextAlignmentOptions.Center);
            _empty.textWrappingMode = TextWrappingModes.Normal;
            _empty.color = PanelUi.DimTextColor;

            float footer = Height - Padding - FooterHeight;
            _previous = PanelUi.CreateButton(canvas, "Previous", "<", new Rect(Padding, footer, FooterHeight, FooterHeight), FontSize, () => actions.Page(-1)).gameObject;
            _next = PanelUi.CreateButton(canvas, "Next", ">", new Rect(Width - Padding - FooterHeight, footer, FooterHeight, FooterHeight), FontSize, () => actions.Page(1)).gameObject;
            float textStart = Padding + FooterHeight + Gap;
            _description = PanelUi.CreateText(canvas, "Description", new Rect(textStart, footer, Width - 2f * textStart, FooterHeight), SmallFontSize, TextAlignmentOptions.Center);
            _description.textWrappingMode = TextWrappingModes.Normal;
            _description.overflowMode = TextOverflowModes.Ellipsis;
            _description.color = PanelUi.DimTextColor;
        }

        void CreateBehaviour(RectTransform canvas, int index, Rect area, Actions actions)
        {
            RectTransform row = PanelUi.CreateRect(canvas, "Behaviour " + index, area);
            _behaviours[index] = row.gameObject;
            float nameWidth = area.width - SwitchWidth - StepWidth - 2f * RowGap;
            _names[index] = PanelUi.CreateButton(row, "Name", "", new Rect(0f, 0f, nameWidth, RowHeight), FontSize, () => actions.Open(index));
            _nameLabels[index] = _names[index].GetComponentInChildren<TextMeshProUGUI>();
            _names[index].gameObject.AddComponent<PointerHover>().Entered += () => actions.Hover(index);
            _switches[index] = PanelUi.CreateButton(row, "Switch", "", new Rect(nameWidth + RowGap, 0f, SwitchWidth, RowHeight), FontSize, () => actions.Switch(index));
            _switchLabels[index] = _switches[index].GetComponentInChildren<TextMeshProUGUI>();
            _removes[index] = PanelUi.CreateButton(row, "Remove", "x", new Rect(area.width - StepWidth, 0f, StepWidth, RowHeight), FontSize, () => actions.Remove(index)).gameObject;
        }

        public GameObject Root { get; }

        // Everything that is not shown again after this stays away.
        public void Clear()
        {
            _back.SetActive(false);
            _part.SetActive(false);
            _heading.text = "";
            _extra.SetActive(false);
            _colors.SetActive(false);
            _empty.text = "";
            foreach (Button tab in _tabs)
                tab.gameObject.SetActive(false);
            foreach (SettingRowView row in _rows)
                row.Hide();
            foreach (GameObject behaviour in _behaviours)
                behaviour.SetActive(false);
            _add.SetActive(false);
            foreach (Button choice in _choices)
                choice.gameObject.SetActive(false);
            ShowPages(1);
            ShowDescription("");
        }

        // part: what the button for picking one says; null when there are none.
        public void ShowTitle(string title, bool canGoBack, string part)
        {
            _title.text = title;
            _back.SetActive(canGoBack);
            _part.SetActive(part != null);
            _partLabel.text = part;
            float start = Padding + 4f + (canGoBack ? BackWidth + Gap : 0f);
            _title.rectTransform.anchoredPosition = new Vector2(start, -Padding);
            _title.rectTransform.sizeDelta = new Vector2(Width - Padding - start - (part != null ? PartWidth + Gap : 0f), HeaderHeight);
        }

        public void ShowTabs(IReadOnlyList<string> titles, int chosen)
        {
            float width = (Inner - (titles.Count - 1) * Gap) / titles.Count;
            for (int i = 0; i < titles.Count; i++)
            {
                _tabs[i].gameObject.SetActive(true);
                var rect = (RectTransform)_tabs[i].transform;
                rect.anchoredPosition = new Vector2(Padding + i * (width + Gap), rect.anchoredPosition.y);
                rect.sizeDelta = new Vector2(width, HeaderHeight);
                _tabLabels[i].rectTransform.sizeDelta = rect.sizeDelta;
                _tabLabels[i].text = titles[i];
                PanelUi.SetColor(_tabs[i], i == chosen ? PanelUi.AccentColor : PanelUi.ButtonColor);
            }
        }

        // extra: a button beside it; null for none.
        public void ShowHeading(string text, string extra)
        {
            _heading.text = text;
            _extra.SetActive(extra != null);
            _extraLabel.text = extra;
        }

        public void ShowAdd() => _add.SetActive(true);

        public void ShowEmpty(string text) => _empty.text = text;

        public void ShowPages(int count)
        {
            _previous.SetActive(count > 1);
            _next.SetActive(count > 1);
        }

        public void ShowDescription(string text) => _description.text = text;

        public void ShowRow(int index, SettingField field, object settings) => _rows[index].Show(field, settings);

        public void RefreshRow(int index, SettingField field, object settings) => _rows[index].Refresh(field, settings);

        public void ShowBehaviour(int index, string name, bool canOpen, bool on, bool canRemove)
        {
            _behaviours[index].SetActive(true);
            _nameLabels[index].text = name;
            _names[index].interactable = canOpen;
            _switchLabels[index].text = on ? "On" : "Off";
            PanelUi.SetColor(_switches[index], on ? PanelUi.AccentColor : PanelUi.ButtonColor);
            _removes[index].SetActive(canRemove);
        }

        public void ShowChoice(int index, string label, bool chosen, bool possible)
        {
            _choices[index].gameObject.SetActive(true);
            _choices[index].interactable = possible;
            _choiceLabels[index].text = label;
            _choiceLabels[index].color = possible ? PanelUi.TextColor : PanelUi.DimTextColor;
            PanelUi.SetColor(_choices[index], chosen ? PanelUi.AccentColor : PanelUi.ButtonColor);
        }

        public void ShowColors(Color color, bool hasAlpha)
        {
            _colors.SetActive(true);
            _color.color = new Color(color.r, color.g, color.b);
            _opacity.SetActive(hasAlpha);
            _opacityLabel.text = $"Opacity {Mathf.RoundToInt(color.a * 100f)}%";
        }
    }
}
