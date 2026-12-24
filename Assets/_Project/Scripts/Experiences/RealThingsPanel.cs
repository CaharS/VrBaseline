using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // Next to the seat and table in the hub: everything else that stands in the player's real room. Adding, removing and
    // putting it right.
    public class RealThingsPanel : MonoBehaviour
    {
        const int RowsPerPage = 4;
        const int KindsPerRow = 3;
        const float Padding = 16f;
        const float Gap = 8f;
        const float Width = 486f;
        const float Inside = Width - 2f * Padding;
        const float TitleHeight = 44f;
        const float TextHeight = 50f;
        const float ButtonHeight = 48f;
        const float RowHeight = 44f;
        const float RemoveWidth = 96f;
        const float PageWidth = 52f;
        const float FontSize = 18f;

        static readonly RealThingKind[] s_Kinds = { RealThingKind.Pole, RealThingKind.Wall, RealThingKind.Box, RealThingKind.Table, RealThingKind.Chair };

        [SerializeField] RealFurniture _furniture;
        [SerializeField] FurnitureMeasuring _measuring;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Camera _camera;
        [SerializeField] float _metersPerUnit = 0.002f;

        readonly TextMeshProUGUI[] _rows = new TextMeshProUGUI[RowsPerPage];
        readonly GameObject[] _removes = new GameObject[RowsPerPage];
        TextMeshProUGUI _title;
        GameObject _previous;
        GameObject _next;
        Button _check;
        TextMeshProUGUI _shown;
        int _page;
        int _count;

        List<RealThing> Things => _furniture.Room.things;

        void OnEnable()
        {
            if (_title == null)
                Create();
            _pointer.SetInUse(this, true);
            _furniture.Changed += Show;
            _count = Things.Count;
            Show();
        }

        void OnDisable()
        {
            _furniture.Changed -= Show;
            _pointer.SetInUse(this, false);
        }

        void Create()
        {
            float kindsTop = Padding + TitleHeight + TextHeight + Gap;
            int kindRows = (s_Kinds.Length + KindsPerRow - 1) / KindsPerRow;
            float rowsTop = kindsTop + kindRows * (ButtonHeight + Gap) + Gap;
            float lastTop = rowsTop + RowsPerPage * (RowHeight + Gap) + Gap;
            RectTransform canvas = PanelUi.CreateCanvas(transform, new Vector2(Width, lastTop + ButtonHeight + Padding), _metersPerUnit, _camera);

            float pages = Width - Padding - 2f * PageWidth - Gap;
            _title = PanelUi.CreateText(canvas, "Title", new Rect(Padding, Padding - 4f, pages - Padding - Gap, TitleHeight), 28f, TextAlignmentOptions.MidlineLeft);
            _title.fontStyle = FontStyles.Bold;
            _previous = PanelUi.CreateButton(canvas, "Previous", "<", new Rect(pages, Padding - 4f, PageWidth, TitleHeight), 26f, () => Turn(-1)).gameObject;
            _next = PanelUi.CreateButton(canvas, "Next", ">", new Rect(pages + PageWidth + Gap, Padding - 4f, PageWidth, TitleHeight), 26f, () => Turn(1)).gameObject;
            TextMeshProUGUI text = PanelUi.CreateText(canvas, "Text", new Rect(Padding, Padding + TitleHeight, Inside, TextHeight), FontSize, TextAlignmentOptions.TopLeft);
            text.text = "Touch what stands in your room. It stays around you\nin every experience, wherever you go.";
            text.color = PanelUi.DimTextColor;

            float kindWidth = (Inside - (KindsPerRow - 1) * Gap) / KindsPerRow;
            for (int i = 0; i < s_Kinds.Length; i++)
            {
                RealThingKind kind = s_Kinds[i];
                var area = new Rect(Padding + i % KindsPerRow * (kindWidth + Gap), kindsTop + i / KindsPerRow * (ButtonHeight + Gap), kindWidth, ButtonHeight);
                PanelUi.CreateButton(canvas, "Add " + kind, "+ " + RealThingWords.Name(kind), area, FontSize, () => _measuring.MeasureThing(kind));
            }

            for (int i = 0; i < RowsPerPage; i++)
            {
                int row = i;
                float top = rowsTop + i * (RowHeight + Gap);
                _rows[i] = PanelUi.CreateText(canvas, "Thing " + i, new Rect(Padding, top, Inside - RemoveWidth - Gap, RowHeight), FontSize, TextAlignmentOptions.MidlineLeft);
                _removes[i] = PanelUi.CreateButton(canvas, "Remove " + i, "Remove", new Rect(Width - Padding - RemoveWidth, top, RemoveWidth, RowHeight), FontSize, () => Remove(row)).gameObject;
            }

            float half = (Inside - Gap) * 0.5f;
            _check = PanelUi.CreateButton(canvas, "Check", "Do they match?", new Rect(Padding, lastTop, half, ButtonHeight), FontSize, _measuring.Check);
            _shown = PanelUi.CreateButton(canvas, "Shown", "", new Rect(Padding + half + Gap, lastTop, half, ButtonHeight), FontSize, SwitchShown).GetComponentInChildren<TextMeshProUGUI>();
        }

        void Turn(int by)
        {
            int pages = PageCount;
            _page = (_page + by + pages) % pages;
            Show();
        }

        int PageCount => Mathf.Max(1, (Things.Count + RowsPerPage - 1) / RowsPerPage);

        void Remove(int row) => _measuring.AskToRemove(Things[_page * RowsPerPage + row]);

        void SwitchShown()
        {
            _furniture.Room.showsThingsOnlyNear = !_furniture.Room.showsThingsOnlyNear;
            _furniture.ApplyThings();
        }

        void Show()
        {
            // What was added last is on the last page.
            if (Things.Count > _count)
                _page = PageCount - 1;
            _count = Things.Count;
            _page = Mathf.Min(_page, PageCount - 1);
            _title.text = PageCount > 1 ? $"Your real things  {_page + 1}/{PageCount}" : "Your real things";
            _previous.SetActive(PageCount > 1);
            _next.SetActive(PageCount > 1);
            for (int i = 0; i < RowsPerPage; i++)
            {
                int index = _page * RowsPerPage + i;
                bool used = index < Things.Count;
                _removes[i].SetActive(used);
                _rows[i].text = used ? RealThingWords.Describe(Things[index]) : index == 0 ? "Nothing here yet." : "";
                _rows[i].color = used ? PanelUi.TextColor : PanelUi.DimTextColor;
            }
            _check.interactable = !_furniture.Room.IsEmpty;
            _shown.text = _furniture.Room.showsThingsOnlyNear ? "Shown: when near" : "Shown: always";
        }
    }
}
