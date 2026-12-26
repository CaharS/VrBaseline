using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;

namespace VrBaseline.Experiences
{
    // The library wall: cards on the left, the chosen experience on the right. Built once in code.
    public sealed class HubPanelView
    {
        public const int CardsPerPage = 6;
        const int Columns = 3;
        const float Padding = 16f;
        const float Gap = 12f;
        const float HeaderHeight = 48f;
        const float CardWidth = 200f;
        const float CardHeight = 200f;
        const float CoverHeight = CardWidth * CoverImage.Height / CoverImage.Width;
        const float DetailWidth = 330f;
        const float DetailCoverHeight = DetailWidth * CoverImage.Height / CoverImage.Width;
        const float ButtonHeight = 48f;
        const float CardsWidth = Columns * CardWidth + (Columns - 1) * Gap;
        const float PageButton = 52f;
        const float PageWidth = 56f;
        const float PagesLeft = Padding + CardsWidth - 2f * PageButton - PageWidth;
        const float VolumeButton = 44f;
        const float VolumeWidth = 122f;
        const float VolumeLeft = PagesLeft - Gap - 2f * VolumeButton - VolumeWidth;
        const float NewWidth = 84f;
        const float NewLeft = VolumeLeft - Gap - NewWidth;
        const float CardsHeight = CardsPerPage / Columns * (CardHeight + Gap) - Gap;
        const float Width = Padding * 3f + CardsWidth + DetailWidth;
        const float Height = Padding * 2f + HeaderHeight + Gap + CardsHeight;

        static readonly Color CardColor = new Color(0.15f, 0.17f, 0.2f);
        static readonly Color SelectedColor = new Color(0.27f, 0.36f, 0.48f);
        static readonly Color s_MainColor = new Color(0.18f, 0.45f, 0.3f);
        static readonly Color EmptyCoverColor = new Color(0.22f, 0.27f, 0.34f);

        readonly Card[] _cards = new Card[CardsPerPage];
        readonly TextMeshProUGUI _title;
        readonly TextMeshProUGUI _newLabel;
        readonly TextMeshProUGUI _pages;
        readonly GameObject _previous;
        readonly GameObject _next;
        readonly GameObject _detail;
        readonly RawImage _cover;
        readonly TextMeshProUGUI _name;
        readonly TextMeshProUGUI _credit;
        readonly TextMeshProUGUI _description;
        readonly TextMeshProUGUI _notice;
        readonly Button _play;
        readonly TextMeshProUGUI _playLabel;
        readonly Button _edit;
        readonly Button _rename;
        readonly Button _copy;
        readonly Button _delete;
        readonly TextMeshProUGUI _deleteLabel;
        readonly GameObject _folder;
        readonly Button _convert;
        readonly TextMeshProUGUI _convertLabel;
        readonly TextMeshProUGUI _hint;
        readonly TextMeshProUGUI _volume;
        bool _starting;

        sealed class Card
        {
            public GameObject Root;
            public Button Button;
            public RawImage Cover;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Tag;
        }

        public HubPanelView(Transform parent, float metersPerUnit, Camera eventCamera, HubPanel panel)
        {
            RectTransform canvas = PanelUi.CreateCanvas(parent, new Vector2(Width, Height), metersPerUnit, eventCamera);

            _title = PanelUi.CreateText(canvas, "Title", new Rect(Padding, Padding, NewLeft - Padding - Gap, HeaderHeight), 30f, TextAlignmentOptions.MidlineLeft);
            _title.fontStyle = FontStyles.Bold;
            float right = Padding + CardsWidth;
            Button start = PanelUi.CreateButton(canvas, "New", "New", new Rect(NewLeft, Padding, NewWidth, HeaderHeight), 22f, panel.ToggleStarts);
            PanelUi.SetColor(start, s_MainColor);
            _newLabel = start.GetComponentInChildren<TextMeshProUGUI>();
            _previous = PanelUi.CreateButton(canvas, "Previous", "<", new Rect(PagesLeft, Padding, PageButton, HeaderHeight), 28f, () => panel.TurnPage(-1)).gameObject;
            _pages = PanelUi.CreateText(canvas, "Pages", new Rect(PagesLeft + PageButton, Padding, PageWidth, HeaderHeight), 20f, TextAlignmentOptions.Center);
            _next = PanelUi.CreateButton(canvas, "Next", ">", new Rect(right - PageButton, Padding, PageButton, HeaderHeight), 28f, () => panel.TurnPage(1)).gameObject;

            _volume = PanelUi.CreateText(canvas, "Volume", new Rect(VolumeLeft + VolumeButton, Padding, VolumeWidth, HeaderHeight), 20f, TextAlignmentOptions.Center);
            CreateRepeat(canvas, "Quieter", "-", VolumeLeft, () => panel.ChangeVolume(-1));
            CreateRepeat(canvas, "Louder", "+", VolumeLeft + VolumeButton + VolumeWidth, () => panel.ChangeVolume(1));

            float top = Padding + HeaderHeight + Gap;
            for (int i = 0; i < CardsPerPage; i++)
            {
                int index = i;
                _cards[i] = CreateCard(canvas, new Rect(Padding + i % Columns * (CardWidth + Gap), top + i / Columns * (CardHeight + Gap),
                    CardWidth, CardHeight), () => panel.SelectCard(index));
            }

            RectTransform detail = PanelUi.CreateRect(canvas, "Detail", new Rect(right + Padding, Padding, DetailWidth, Height - 2f * Padding));
            _detail = detail.gameObject;
            _cover = CreateCover(detail, new Rect(0f, 0f, DetailWidth, DetailCoverHeight));
            float y = DetailCoverHeight + 8f;
            _name = PanelUi.CreateText(detail, "Name", new Rect(0f, y, DetailWidth, 34f), 26f, TextAlignmentOptions.MidlineLeft);
            _name.fontStyle = FontStyles.Bold;
            // The font has no bold ellipsis.
            _name.overflowMode = TextOverflowModes.Truncate;
            _credit = PanelUi.CreateText(detail, "Credit", new Rect(0f, y + 34f, DetailWidth, 42f), 16f, TextAlignmentOptions.TopLeft);
            _credit.color = PanelUi.DimTextColor;
            Wrap(_credit);
            float buttons = detail.sizeDelta.y - 2f * ButtonHeight - Gap;
            float textTop = y + 34f + 44f;
            _description = PanelUi.CreateText(detail, "Description", new Rect(0f, textTop, DetailWidth, buttons - textTop - 44f), 17f, TextAlignmentOptions.TopLeft);
            Wrap(_description);
            _notice = PanelUi.CreateText(detail, "Notice", new Rect(0f, buttons - 42f, DetailWidth, 40f), 15f, TextAlignmentOptions.BottomLeft);
            _notice.color = PanelUi.AccentColor;
            Wrap(_notice);

            const float SmallGap = Gap * 0.5f;
            float quarter = (DetailWidth - 3f * SmallGap) / 4f;
            _play = PanelUi.CreateButton(detail, "Play", "Play", new Rect(0f, buttons, 3f * quarter + 2f * SmallGap, ButtonHeight), 26f, panel.PlaySelected);
            PanelUi.SetColor(_play, s_MainColor);
            _playLabel = _play.GetComponentInChildren<TextMeshProUGUI>();
            _edit = PanelUi.CreateButton(detail, "Edit", "Edit", new Rect(3f * (quarter + SmallGap), buttons, quarter, ButtonHeight), 20f, panel.EditSelected);
            float lower = buttons + ButtonHeight + Gap;
            float fifth = (DetailWidth - 4f * SmallGap) / 5f;
            Rect Cell(int column) => new Rect(column * (fifth + SmallGap), lower, fifth, ButtonHeight);
            _rename = PanelUi.CreateButton(detail, "Rename", "Rename", Cell(0), 15f, panel.RenameSelected);
            _copy = PanelUi.CreateButton(detail, "Copy", "Copy", Cell(1), 15f, panel.CopySelected);
            _delete = PanelUi.CreateButton(detail, "Delete", "Delete", Cell(2), 15f, panel.DeleteSelected);
            _deleteLabel = _delete.GetComponentInChildren<TextMeshProUGUI>();
            _convert = PanelUi.CreateButton(detail, "Unpack", "Unpack", Cell(3), 15f, panel.ConvertSelected);
            _convertLabel = _convert.GetComponentInChildren<TextMeshProUGUI>();
            _folder = PanelUi.CreateButton(detail, "Folder", "Folder", Cell(4), 15f, panel.OpenFolder).gameObject;

            _hint = PanelUi.CreateText(canvas, "Hint", new Rect(Padding, top, CardsWidth, CardsHeight), 22f, TextAlignmentOptions.Center);
            _hint.color = PanelUi.DimTextColor;
        }

        static void CreateRepeat(RectTransform canvas, string name, string label, float left, Action onPress) =>
            PanelUi.CreateButton(canvas, name, label, new Rect(left, Padding, VolumeButton, HeaderHeight), 28f, () => { })
                .gameObject.AddComponent<RepeatButton>().Pressed += onPress;

        public void ShowVolume(float volume) => _volume.SetText($"Sound {Mathf.RoundToInt(volume * 100f)}%");

        // starting: what a new experience can begin with, instead of the library.
        public void ShowPage(int page, int pageCount, string hint, bool starting)
        {
            _starting = starting;
            _title.text = starting ? "New" : "Library";
            _newLabel.text = starting ? "Back" : "New";
            _pages.text = pageCount > 1 ? $"{page + 1}/{pageCount}" : "";
            _previous.SetActive(pageCount > 1);
            _next.SetActive(pageCount > 1);
            _hint.text = hint;
        }

        public void ShowCard(int index, LibraryEntry entry, Texture cover, bool selected)
        {
            Card card = _cards[index];
            card.Root.SetActive(entry != null);
            if (entry == null)
                return;
            SetCover(card.Cover, cover);
            card.Name.text = entry.Manifest.name;
            card.Tag.text = entry.Error != null ? "Cannot be opened" : TagOf(entry.Source) + (entry.IsFolder ? ", folder" : "");
            card.Tag.color = entry.Error != null ? PanelUi.AccentColor : PanelUi.DimTextColor;
            PanelUi.SetColor(card.Button, selected ? SelectedColor : CardColor);
        }

        public void ShowDetail(LibraryEntry entry, Texture cover, string notice, bool confirmDelete)
        {
            _detail.SetActive(entry != null);
            if (entry == null)
                return;
            ExperienceManifest manifest = entry.Manifest;
            SetCover(_cover, cover);
            _name.text = manifest.name;
            string credit = manifest.author.Length > 0 ? "by " + manifest.author : TagOf(entry.Source);
            if (manifest.remixOf != null && manifest.remixOf.name.Length > 0)
                credit += "\nRemix of " + manifest.remixOf.name + (manifest.remixOf.author.Length > 0 ? " by " + manifest.remixOf.author : "");
            _credit.text = credit;
            _description.text = manifest.description;
            _notice.text = notice ?? entry.Error
                ?? (entry.NeedsNewerPlatform ? "Made with a newer version: some things may not work." : "");
            bool opens = entry.Error == null;
            _playLabel.text = _starting ? "Build" : "Play";
            foreach (Button button in new[] { _edit, _rename, _copy, _delete })
                button.gameObject.SetActive(!_starting);
            _folder.SetActive(!_starting && !Application.isMobilePlatform);
            _convert.gameObject.SetActive(!_starting && !Application.isMobilePlatform);
            _convert.interactable = opens && !entry.IsBuiltIn;
            _convertLabel.text = entry.IsFolder ? "Pack" : "Unpack";
            _play.interactable = opens;
            _edit.interactable = opens;
            _rename.interactable = opens && !entry.IsBuiltIn;
            _copy.interactable = opens;
            _delete.interactable = !entry.IsBuiltIn;
            _deleteLabel.text = confirmDelete ? "Sure?" : "Delete";
        }

        static string TagOf(LibrarySource source) =>
            source == LibrarySource.BuiltIn ? "Built-in" : source == LibrarySource.Mine ? "Mine" : source == LibrarySource.Start ? "" : "Imported";

        static Card CreateCard(RectTransform canvas, Rect area, UnityEngine.Events.UnityAction onClick)
        {
            var card = new Card { Button = PanelUi.CreateButton(canvas, "Card", null, area, 0f, onClick) };
            card.Root = card.Button.gameObject;
            var rect = (RectTransform)card.Root.transform;
            card.Cover = CreateCover(rect, new Rect(0f, 0f, CardWidth, CoverHeight));
            card.Name = PanelUi.CreateText(rect, "Name", new Rect(8f, CoverHeight + 4f, CardWidth - 16f, 48f), 19f, TextAlignmentOptions.TopLeft);
            Wrap(card.Name);
            card.Tag = PanelUi.CreateText(rect, "Tag", new Rect(8f, CardHeight - 26f, CardWidth - 16f, 22f), 14f, TextAlignmentOptions.MidlineLeft);
            return card;
        }

        static RawImage CreateCover(RectTransform parent, Rect area)
        {
            var image = PanelUi.CreateRect(parent, "Cover", area).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        static void SetCover(RawImage image, Texture cover)
        {
            image.texture = cover;
            image.color = cover != null ? Color.white : EmptyCoverColor;
        }

        static void Wrap(TextMeshProUGUI text)
        {
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }
    }
}
