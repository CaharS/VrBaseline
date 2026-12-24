using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // On the other side of the mirror in the hub: where the player's real seat and table are, and measuring them.
    public class FurniturePanel : MonoBehaviour
    {
        const float Padding = 16f;
        const float Gap = 8f;
        const float Width = 486f;
        const float TitleHeight = 40f;
        const float TextHeight = 58f;
        const float RowHeight = 56f;
        const float ButtonWidth = 146f;
        const float FontSize = 19f;

        [SerializeField] RealFurniture _furniture;
        [SerializeField] FurnitureMeasuring _measuring;
        [SerializeField] PanelPointer _pointer;
        [SerializeField] Camera _camera;
        [SerializeField] float _metersPerUnit = 0.002f;

        TextMeshProUGUI _seat;
        TextMeshProUGUI _table;
        Button _check;
        Button _forget;

        void OnEnable()
        {
            if (_seat == null)
                Create();
            _pointer.SetInUse(this, true);
            _furniture.Changed += Show;
            Show();
        }

        void OnDisable()
        {
            _furniture.Changed -= Show;
            _pointer.SetInUse(this, false);
        }

        void Create()
        {
            float inside = Width - 2f * Padding;
            float seatTop = Padding + TitleHeight + TextHeight + Gap;
            float tableTop = seatTop + RowHeight + Gap;
            float lastTop = tableTop + RowHeight + 2f * Gap;
            RectTransform canvas = PanelUi.CreateCanvas(transform, new Vector2(Width, lastTop + RowHeight + Padding), _metersPerUnit, _camera);
            TextMeshProUGUI title = PanelUi.CreateText(canvas, "Title", new Rect(Padding, Padding - 4f, inside, TitleHeight), 28f, TextAlignmentOptions.MidlineLeft);
            title.text = "Your real seat and table";
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI text = PanelUi.CreateText(canvas, "Text", new Rect(Padding, Padding + TitleHeight, inside, TextHeight), 18f, TextAlignmentOptions.TopLeft);
            text.text = "Measured once, every seat in every experience\nis where your real one is.";
            text.color = PanelUi.DimTextColor;

            _seat = CreateRow(canvas, "Seat", seatTop, _measuring.MeasureSeat);
            _table = CreateRow(canvas, "Table", tableTop, _measuring.MeasureTable);
            float half = (inside - Gap) * 0.5f;
            _check = PanelUi.CreateButton(canvas, "Check", "Check the lines", new Rect(Padding, lastTop, half, RowHeight), FontSize, _measuring.Check);
            _forget = PanelUi.CreateButton(canvas, "Forget", "Forget both", new Rect(Padding + half + Gap, lastTop, half, RowHeight), FontSize, _measuring.Forget);
        }

        static TextMeshProUGUI CreateRow(RectTransform canvas, string label, float top, UnityEngine.Events.UnityAction measure)
        {
            float right = Width - Padding - ButtonWidth;
            PanelUi.CreateButton(canvas, "Measure " + label, "Measure", new Rect(right, top, ButtonWidth, RowHeight), FontSize, measure);
            return PanelUi.CreateText(canvas, label, new Rect(Padding, top, right - Padding - Gap, RowHeight), FontSize, TextAlignmentOptions.MidlineLeft);
        }

        void Show()
        {
            RealSeat seat = _furniture.Room.seat;
            RealTable table = _furniture.Room.table;
            _seat.text = "Seat: " + (seat != null ? $"eyes {FurnitureMeasuring.Centimetres(seat.eyes.y)} cm high" : "not measured");
            _table.text = "Table: " + (table != null
                ? $"{FurnitureMeasuring.Centimetres(table.width)} x {FurnitureMeasuring.Centimetres(table.depth)} cm, {FurnitureMeasuring.Centimetres(table.front.y)} cm high"
                : "not measured");
            _check.interactable = _forget.interactable = seat != null || table != null;
        }
    }
}
