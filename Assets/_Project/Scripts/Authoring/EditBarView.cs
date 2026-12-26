using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Models;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The small panel over one hand while editing: what is selected, how the player gets around, and the
    // commands for the selection and the experience. At the monitor nobody walks, so there is no navigation.
    public sealed class EditBarView
    {
        const float Width = 400f;
        const int RowCount = 7;
        const float Padding = 8f;
        const float Gap = 4f;
        const float RowHeight = 36f;
        const float FontSize = 16f;
        const float SmallFontSize = 14f;
        const float ModeWidth = 68f;
        const float StepWidth = 36f;
        const float BudgetHeight = 20f;
        const float BudgetFontSize = 13f;
        public const float Height = Padding * 2f + (RowHeight + Gap) * RowCount + BudgetHeight;

        static readonly Color s_FineColor = new Color(0.45f, 0.8f, 0.5f);
        static readonly Color s_MuchColor = new Color(0.95f, 0.8f, 0.3f);
        static readonly Color s_TooMuchColor = new Color(1f, 0.4f, 0.35f);

        static readonly string[] s_ModeNames = { "Walk", "Fly", "Model" };

        readonly TextMeshProUGUI _title;
        readonly TextMeshProUGUI _size;
        readonly TextMeshProUGUI _hint;
        readonly TextMeshProUGUI _snapLabel;
        readonly Button[] _modes = new Button[s_ModeNames.Length];
        readonly Button _snap;
        readonly Button _physics;
        readonly Button _several;
        readonly Button _deselect;
        readonly Button _add;
        readonly Button _properties;
        readonly Button _rules;
        readonly TextMeshProUGUI _parts;
        readonly TextMeshProUGUI _moving;
        readonly TextMeshProUGUI _drawn;
        readonly Button _save;
        readonly Button _undo;
        readonly Button _redo;
        readonly Button _copy;
        readonly Button _delete;
        readonly Button _open;
        readonly TextMeshProUGUI _openLabel;
        readonly Button _join;
        readonly Button _split;
        readonly Button _keep;
        bool _isInside;
        Vector3 _shownSize = -Vector3.one;
        (int, int, int, int) _shownBudget = (-1, -1, -1, -1);

        public EditBarView(Transform parent, float metersPerUnit, Camera eventCamera, EditNavigation navigation, EditTools tools,
            ExperienceSaver saver, Action onKeep, Action onAdd, Action onProperties, Action onRules, Action onPlay)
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
            for (int i = 0; navigation != null && i < _modes.Length; i++)
            {
                TravelMode mode = TravelMode.Walk + i;
                _modes[i] = PanelUi.CreateButton(canvas, s_ModeNames[i], s_ModeNames[i],
                    new Rect(Padding + i * (ModeWidth + Gap), y, ModeWidth, RowHeight), FontSize, () => navigation.SetMode(mode));
            }
            float snap = Padding + (navigation != null ? _modes.Length * (ModeWidth + Gap) : 0f);
            float last = Width - Padding - StepWidth;
            CreateStep(canvas, "Finer", "-", snap, y, () => tools.ChangeStep(-1));
            _snap = PanelUi.CreateButton(canvas, "Snap", "", new Rect(snap + StepWidth + 2f, y, last - snap - StepWidth - 4f, RowHeight), FontSize, tools.ToggleSnap);
            _snapLabel = _snap.GetComponentInChildren<TextMeshProUGUI>();
            CreateStep(canvas, "Coarser", "+", last, y, () => tools.ChangeStep(1));

            y += RowHeight + Gap;
            _undo = PanelUi.CreateButton(canvas, "Undo", "Undo", Cell(0, y), FontSize, tools.Undo);
            _redo = PanelUi.CreateButton(canvas, "Redo", "Redo", Cell(1, y), FontSize, tools.Redo);
            _copy = PanelUi.CreateButton(canvas, "Copy", "Copy", Cell(2, y), FontSize, tools.Copy);
            _delete = PanelUi.CreateButton(canvas, "Delete", "Delete", Cell(3, y), FontSize, tools.Delete);

            y += RowHeight + Gap;
            _open = PanelUi.CreateButton(canvas, "Open parts", "Parts", Cell(0, y), SmallFontSize, tools.ToggleOpen);
            _openLabel = _open.GetComponentInChildren<TextMeshProUGUI>();
            _join = PanelUi.CreateButton(canvas, "Join", "Join", Cell(1, y), SmallFontSize, tools.Join);
            _split = PanelUi.CreateButton(canvas, "Split", "Split", Cell(2, y), SmallFontSize, tools.Split);
            _keep = PanelUi.CreateButton(canvas, "Keep", "Keep", Cell(3, y), SmallFontSize, () => onKeep());

            y += RowHeight + Gap;
            _add = PanelUi.CreateButton(canvas, "Add", "Add", Cell(0, y, 5), SmallFontSize, () => onAdd());
            _properties = PanelUi.CreateButton(canvas, "Properties", "Properties", Cell(1, y, 5), SmallFontSize, () => onProperties());
            _rules = PanelUi.CreateButton(canvas, "Rules", "Rules", Cell(2, y, 5), SmallFontSize, () => onRules());
            _several = PanelUi.CreateButton(canvas, "Multi select", "Multi", Cell(3, y, 5), SmallFontSize, tools.ToggleSeveral);
            _physics = PanelUi.CreateButton(canvas, "Physics", "Physics", Cell(4, y, 5), SmallFontSize, tools.TogglePhysics);

            y += RowHeight + Gap;
            _save = PanelUi.CreateButton(canvas, "Save", "Save", Cell(0, y), FontSize, saver.Save);
            PanelUi.CreateButton(canvas, "Save as", "Save as", Cell(1, y), FontSize, saver.SaveAs);
            PanelUi.CreateButton(canvas, "Start here", "Start here", Cell(2, y), FontSize, tools.MoveStart);
            PanelUi.CreateButton(canvas, "Play", "Play", Cell(3, y), FontSize, () => onPlay());

            y += RowHeight + Gap;
            _hint = PanelUi.CreateText(canvas, "Hint", new Rect(Padding + 4f, y, Width - Padding * 2f - 8f, RowHeight), SmallFontSize, TextAlignmentOptions.MidlineLeft);
            _hint.color = PanelUi.DimTextColor;
            _hint.textWrappingMode = TextWrappingModes.Normal;

            y += RowHeight + Gap;
            _parts = CreateBudget(canvas, "Parts", 0, y, () => tools.Say("Every part of every object. Many take long to open"));
            _moving = CreateBudget(canvas, "Moving", 1, y, () => tools.Say("Objects that fall and get pushed while playing"));
            _drawn = CreateBudget(canvas, "Drawn", 2, y, () => tools.Say("How much there is to draw from this place while playing"));
        }

        static void CreateStep(RectTransform canvas, string name, string label, float x, float y, UnityEngine.Events.UnityAction onPress) =>
            PanelUi.CreateButton(canvas, name, label, new Rect(x, y, StepWidth, RowHeight), FontSize, onPress);

        static TextMeshProUGUI CreateBudget(RectTransform canvas, string name, int column, float y, Action onHover)
        {
            const float width = (Width - Padding * 2f - 8f) / 3f;
            TextMeshProUGUI text = PanelUi.CreateText(canvas, name, new Rect(Padding + 4f + column * width, y, width, BudgetHeight), BudgetFontSize, TextAlignmentOptions.MidlineLeft);
            text.raycastTarget = true;
            text.gameObject.AddComponent<PointerHover>().Entered += onHover;
            return text;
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

        public void ShowPhysics(bool on) => PanelUi.SetColor(_physics, on ? PanelUi.AccentColor : PanelUi.ButtonColor);

        public void ShowSeveral(bool on) => PanelUi.SetColor(_several, on ? PanelUi.AccentColor : PanelUi.ButtonColor);

        public void ShowShelf(bool open) => PanelUi.SetColor(_add, open ? PanelUi.AccentColor : PanelUi.ButtonColor);

        public void ShowProperties(bool open) => PanelUi.SetColor(_properties, open ? PanelUi.AccentColor : PanelUi.ButtonColor);

        public void ShowRules(bool open) => PanelUi.SetColor(_rules, open ? PanelUi.AccentColor : PanelUi.ButtonColor);

        // Only a warning: green, yellow and red.
        public void ShowBudget(ExperienceBudget budget, int drawn)
        {
            var numbers = (budget.Parts, budget.Moving, drawn, budget.Triangles);
            if (numbers == _shownBudget)
                return;
            _shownBudget = numbers;
            _parts.SetText("Parts {0}", budget.Parts);
            _parts.color = ColorOf(budget.PartsLevel);
            _moving.SetText("Moving {0}", budget.Moving);
            _moving.color = ColorOf(budget.MovingLevel);
            // Whichever is worse. Only models can have too many triangles.
            ExperienceBudget.Level level = ExperienceBudget.DrawnLevel(drawn);
            if (budget.TrianglesLevel > level)
            {
                level = budget.TrianglesLevel;
                _drawn.text = ModelInfo.Short(budget.Triangles) + " triangles";
            }
            else
            {
                _drawn.SetText("To draw {0}", drawn);
            }
            _drawn.color = ColorOf(level);
        }

        static Color ColorOf(ExperienceBudget.Level level) =>
            level == ExperienceBudget.Level.Fine ? s_FineColor : level == ExperienceBudget.Level.Much ? s_MuchColor : s_TooMuchColor;

        public void ShowUnsaved(bool unsaved) => _save.interactable = unsaved;

        // name: of what is selected, or of the object the player is inside of.
        public void ShowSelection(string name, bool any, bool inside)
        {
            _isInside = inside;
            _title.text = any ? name : inside ? "In " + name : "No selection";
            _copy.interactable = any;
            _delete.interactable = any;
            _deselect.interactable = any;
            _shownSize = -Vector3.one;
            if (!any)
                _size.text = "";
        }

        // Inside an object the way back out, unless a part that can be opened as well is selected.
        public void ShowJoining(bool canJoin, bool canSplit, bool canOpen, bool canKeep)
        {
            _keep.interactable = canKeep;
            _join.interactable = canJoin;
            _split.interactable = canSplit;
            _open.interactable = canOpen || _isInside;
            _openLabel.text = canOpen || !_isInside ? "Parts" : "Done";
            PanelUi.SetColor(_open, _isInside ? PanelUi.AccentColor : PanelUi.ButtonColor);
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

        static Rect Cell(int column, float y, int columns = 4)
        {
            float width = (Width - Padding * 2f - Gap * (columns - 1)) / columns;
            return new Rect(Padding + column * (width + Gap), y, width, RowHeight);
        }
    }
}
