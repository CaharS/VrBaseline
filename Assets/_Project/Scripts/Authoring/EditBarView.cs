using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The small panel over one hand while editing: what is selected, how the player gets around, and the
    // commands for the selection and the experience.
    public sealed class EditBarView
    {
        const float Width = 400f;
        const int RowCount = 6;
        const float Padding = 8f;
        const float Gap = 4f;
        const float RowHeight = 36f;
        const float FontSize = 16f;
        const float SmallFontSize = 14f;
        public const float Height = Padding * 2f + RowHeight * RowCount + Gap * (RowCount - 1);

        static readonly string[] s_ModeNames = { "Walk", "Fly", "Model" };

        readonly TextMeshProUGUI _title;
        readonly TextMeshProUGUI _size;
        readonly TextMeshProUGUI _hint;
        readonly TextMeshProUGUI _snapLabel;
        readonly TextMeshProUGUI _physicsLabel;
        readonly Button[] _modes = new Button[s_ModeNames.Length];
        readonly Button _snap;
        readonly Button _physics;
        readonly Button _several;
        readonly Button _deselect;
        readonly Button _add;
        readonly Button _save;
        readonly Button _undo;
        readonly Button _redo;
        readonly Button _copy;
        readonly Button _delete;
        Vector3 _shownSize = -Vector3.one;

        public EditBarView(Transform parent, float metersPerUnit, Camera eventCamera, EditNavigation navigation, EditTools tools,
            ExperienceSaver saver, Action onAdd, Action onPlay)
        {
            RectTransform canvas = PanelUi.CreateCanvas(parent, new Vector2(Width, Height), metersPerUnit, eventCamera);
            Root = canvas.gameObject;

            float y = Padding;
            _title = PanelUi.CreateText(canvas, "Selected", new Rect(Padding + 4f, y, 124f, RowHeight), FontSize, TextAlignmentOptions.MidlineLeft);
            _title.fontStyle = FontStyles.Bold;
            _title.overflowMode = TextOverflowModes.Ellipsis;
            _size = PanelUi.CreateText(canvas, "Size", new Rect(138f, y, Cell(3, y).x - 146f, RowHeight), SmallFontSize, TextAlignmentOptions.MidlineRight);
            _size.color = PanelUi.DimTextColor;
            _deselect = PanelUi.CreateButton(canvas, "Deselect", "Deselect", Cell(3, y), SmallFontSize, tools.Deselect);

            y += RowHeight + Gap;
            for (int i = 0; i < _modes.Length; i++)
            {
                TravelMode mode = TravelMode.Walk + i;
                _modes[i] = PanelUi.CreateButton(canvas, s_ModeNames[i], s_ModeNames[i], Cell(i, y), FontSize, () => navigation.SetMode(mode));
            }
            _snap = PanelUi.CreateButton(canvas, "Snap", "", Cell(3, y), FontSize, tools.ToggleSnap);
            _snapLabel = _snap.GetComponentInChildren<TextMeshProUGUI>();

            y += RowHeight + Gap;
            _undo = PanelUi.CreateButton(canvas, "Undo", "Undo", Cell(0, y), FontSize, tools.Undo);
            _redo = PanelUi.CreateButton(canvas, "Redo", "Redo", Cell(1, y), FontSize, tools.Redo);
            _copy = PanelUi.CreateButton(canvas, "Copy", "Copy", Cell(2, y), FontSize, tools.Copy);
            _delete = PanelUi.CreateButton(canvas, "Delete", "Delete", Cell(3, y), FontSize, tools.Delete);

            y += RowHeight + Gap;
            _add = PanelUi.CreateButton(canvas, "Add", "Add", Cell(0, y), FontSize, () => onAdd());
            _several = PanelUi.CreateButton(canvas, "Multi select", "Multi select", Cell(1, y), SmallFontSize, tools.ToggleSeveral);
            _physics = PanelUi.CreateButton(canvas, "Physics", "", Cell(2, y), FontSize, tools.TogglePhysics);
            _physicsLabel = _physics.GetComponentInChildren<TextMeshProUGUI>();
            PanelUi.CreateButton(canvas, "Start here", "Start here", Cell(3, y), FontSize, tools.MoveStart);

            y += RowHeight + Gap;
            _save = PanelUi.CreateButton(canvas, "Save", "Save", Cell(0, y), FontSize, saver.Save);
            PanelUi.CreateButton(canvas, "Save as", "Save as", Cell(1, y), FontSize, saver.SaveAs);
            Rect play = Cell(2, y);
            play.xMax = Cell(3, y).xMax;
            PanelUi.CreateButton(canvas, "Play", "Play", play, FontSize, () => onPlay());

            y += RowHeight + Gap;
            _hint = PanelUi.CreateText(canvas, "Hint", new Rect(Padding + 4f, y, Width - Padding * 2f - 8f, RowHeight), SmallFontSize, TextAlignmentOptions.MidlineLeft);
            _hint.color = PanelUi.DimTextColor;
            _hint.textWrappingMode = TextWrappingModes.Normal;
        }

        public GameObject Root { get; }

        public void ShowMode(TravelMode mode)
        {
            for (int i = 0; i < _modes.Length; i++)
                PanelUi.SetColor(_modes[i], mode == TravelMode.Walk + i ? PanelUi.AccentColor : PanelUi.ButtonColor);
        }

        public void ShowSnap(bool on, float step)
        {
            _snapLabel.text = !on ? "Snap off" : step < 1f ? $"Snap {step * 100f:0} cm" : $"Snap {step:0.#} m";
            PanelUi.SetColor(_snap, on ? PanelUi.AccentColor : PanelUi.ButtonColor);
        }

        public void ShowPhysics(bool on)
        {
            _physicsLabel.text = on ? "Physics on" : "Physics off";
            PanelUi.SetColor(_physics, on ? PanelUi.AccentColor : PanelUi.ButtonColor);
        }

        public void ShowSeveral(bool on) => PanelUi.SetColor(_several, on ? PanelUi.AccentColor : PanelUi.ButtonColor);

        public void ShowShelf(bool open) => PanelUi.SetColor(_add, open ? PanelUi.AccentColor : PanelUi.ButtonColor);

        public void ShowUnsaved(bool unsaved) => _save.interactable = unsaved;

        public void ShowSelection(string name)
        {
            bool any = !string.IsNullOrEmpty(name);
            _title.text = any ? name : "No selection";
            _copy.interactable = any;
            _delete.interactable = any;
            _deselect.interactable = any;
            _shownSize = -Vector3.one;
            if (!any)
                _size.text = "";
        }

        // Called every frame while something is selected; only writes when the number shown would change.
        public void ShowSize(Vector3 metres)
        {
            if ((metres - _shownSize).sqrMagnitude < 0.004f * 0.004f)
                return;
            _shownSize = metres;
            _size.SetText("{0:2} x {1:2} x {2:2} m", metres.x, metres.y, metres.z);
        }

        public void ShowSteps(bool canUndo, bool canRedo, string hint)
        {
            _undo.interactable = canUndo;
            _redo.interactable = canRedo;
            _hint.text = hint;
        }

        static Rect Cell(int column, float y)
        {
            float width = (Width - Padding * 2f - Gap * 3f) / 4f;
            return new Rect(Padding + column * (width + Gap), y, width, RowHeight);
        }
    }
}
