using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Behaviours.Sensors;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Models;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // A panel above the edit bar with settings in rows. What cannot be stepped through or turned with the hand is
    // asked for: words, tags and colours on a page of their own, texts and exact numbers on the keyboard.
    public abstract class FieldPanel : IValueTurner
    {
        protected enum Page
        {
            Fields,
            // Whatever else the panel lists.
            List,
            Choices,
            Colors,
        }

        protected sealed class Choice
        {
            public string Label;
            public string Description = "";
            // Why it cannot be chosen; null when it can.
            public string Problem;
            public Func<bool> IsChosen;
            public Action Choose;
            public Action Hover;
        }

        protected const int LongestWord = 24;
        protected const int LongestText = 200;
        protected const string NewValue = "New number";
        const float LeastOpacity = 0.1f;

        protected readonly PropertyPanelView View;
        protected readonly PropertyPanelView.Actions Actions;
        protected readonly ExperienceLoader Loader;
        protected readonly EditTools Tools;
        protected readonly PromptPanel Prompt;

        protected ExperienceDocument Document;
        protected Page Body;
        protected int PageNumber;
        protected List<SettingField> Fields = new List<SettingField>();
        // The colour that is chosen on its page.
        protected SettingField Picked;
        // A value is held and follows the hand. The rows stay where they are meanwhile.
        protected bool Turning;
        // The last thing that was changed, and the document right after.
        SettingField _lastField;
        bool _lastCounted;
        string _lastWhere;
        int _lastRevision;
        List<Choice> _choices = new List<Choice>();
        bool _wideChoices;
        string _question;
        string _newWord;
        Action<string> _onNewWord;
        float _turnStep;
        List<string> _turnWords;

        protected FieldPanel(Transform parent, float metersPerUnit, Camera eventCamera, ExperienceLoader loader, EditTools tools, PromptPanel prompt, IPanelPointer pointer)
        {
            Loader = loader;
            Tools = tools;
            Prompt = prompt;
            Actions = new PropertyPanelView.Actions
            {
                Extra = OnExtra,
                Page = OnPage,
                Step = OnStep,
                Value = OnValue,
                Clear = place => Write(FieldAt(place), ""),
                Choose = OnChoose,
                Color = WriteColor,
                Opacity = OnOpacity,
                Hover = OnHover,
            };
            View = new PropertyPanelView(parent, metersPerUnit, eventCamera, pointer, this, Actions);
            View.Root.SetActive(false);
        }

        public bool IsOpen => View.Root != null && View.Root.activeSelf;

        // What there was can be gone by the time a question about it is answered.
        protected abstract bool HasSource { get; }

        protected abstract object SourceOf(SettingField field);

        // What the settings belong to, which can have the same ones as something else.
        protected abstract string Where { get; }

        // The new value comes from the one that is there, which can be another one for each object. counts: another press
        // on the same number is the same step to undo.
        protected abstract void WriteEach(SettingField field, Func<object, object> change, bool counts = false);

        protected abstract void ShowPage();

        // In what decides which objects count, tags can also be anything or the player.
        protected abstract bool IsFilter(SettingField field);

        // ---- Showing

        protected void Go(Page body)
        {
            Body = body;
            PageNumber = 0;
            ShowPage();
        }

        // Rows of the first page that are taken by lines, which stand above the settings.
        protected virtual int LinesAbove => 0;

        protected void ShowRows()
        {
            ShowPages(LinesAbove + Fields.Count, PropertyPanelView.RowsPerPage);
            for (int i = 0; i < PropertyPanelView.RowsPerPage; i++)
            {
                if (FieldAt(i) is SettingField field)
                    View.ShowRow(i, field, SourceOf(field));
            }
        }

        // The same rows with other values.
        protected void ShowValues()
        {
            if (Body == Page.Colors)
                ShowColors();
            for (int i = 0; Body == Page.Fields && i < PropertyPanelView.RowsPerPage; i++)
            {
                if (FieldAt(i) is SettingField field)
                    View.RefreshRow(i, field, SourceOf(field));
            }
        }

        protected void ShowChoices()
        {
            int perPage = _wideChoices ? PropertyPanelView.RowsPerPage : PropertyPanelView.ChoicesPerPage;
            View.ShowHeading(_question, _newWord);
            View.ArrangeChoices(_wideChoices);
            ShowPages(_choices.Count, perPage);
            if (_choices.Count == 0)
                View.ShowEmpty("There is nothing to choose from.");
            for (int i = 0; i < perPage && ChoiceAt(i) is Choice choice; i++)
                View.ShowChoice(i, choice.Label, choice.IsChosen != null && choice.IsChosen(), choice.Problem == null);
        }

        protected void ShowColorPage()
        {
            View.ShowHeading(Picked.Label, null);
            View.ShowDescription(Picked.Description);
            ShowColors();
        }

        void ShowColors() => View.ShowColors((Color)Picked.GetValue(SourceOf(Picked)), Picked.HasAlpha);

        protected void ShowPages(int count, int perPage)
        {
            int pages = Mathf.Max(1, (count + perPage - 1) / perPage);
            PageNumber = Mathf.Clamp(PageNumber, 0, pages - 1);
            View.ShowPages(pages);
        }

        // Of the list, for whoever has one.
        protected virtual (int Count, int PerPage) ListSize => (0, 1);

        void OnPage(int direction)
        {
            (int count, int perPage) = Body == Page.Fields ? (LinesAbove + Fields.Count, PropertyPanelView.RowsPerPage)
                : Body == Page.List ? ListSize
                : (_choices.Count, _wideChoices ? PropertyPanelView.RowsPerPage : PropertyPanelView.ChoicesPerPage);
            int pages = Mathf.Max(1, (count + perPage - 1) / perPage);
            PageNumber = (PageNumber + direction + pages) % pages;
            ShowPage();
        }

        protected SettingField FieldAt(int place)
        {
            int index = PageNumber * PropertyPanelView.RowsPerPage + place - LinesAbove;
            return index >= 0 && index < Fields.Count ? Fields[index] : null;
        }

        Choice ChoiceAt(int place)
        {
            int index = PageNumber * (_wideChoices ? PropertyPanelView.RowsPerPage : PropertyPanelView.ChoicesPerPage) + place;
            return index < _choices.Count ? _choices[index] : null;
        }

        void OnHover(int place)
        {
            if (Turning)
                return;
            if (Body == Page.Fields && FieldAt(place) is SettingField field)
                View.ShowDescription(field.Description);
            else if (Body <= Page.List)
                HoverLine(place);
            else if (Body == Page.Choices && ChoiceAt(place) is Choice choice)
            {
                View.ShowDescription(choice.Problem ?? choice.Description);
                choice.Hover?.Invoke();
            }
        }

        protected virtual void HoverLine(int place)
        {
        }

        // ---- Asking

        // wide: long lines, one below the other. newWord: what the button for typing another one says.
        protected void Ask(string question, List<Choice> choices, bool wide = false, string newWord = null, Action<string> onNewWord = null)
        {
            _question = question;
            _choices = choices;
            _wideChoices = wide;
            _newWord = newWord;
            _onNewWord = onNewWord;
            Go(Page.Choices);
        }

        void OnChoose(int place)
        {
            if (ChoiceAt(place) is Choice choice && choice.Problem == null)
                choice.Choose();
        }

        protected virtual void OnExtra()
        {
            if (Body == Page.Choices && _onNewWord != null)
                Prompt.AskForText(_question, "", LongestWord, "Add", _onNewWord);
        }

        // ---- Settings

        protected virtual void Step(SettingField field, object copy, int direction) => field.Change(copy, direction);

        void OnStep(int place, int direction)
        {
            if (FieldAt(place) is SettingField field)
                Write(field, ChangedBy(field, copy => Step(field, copy, direction)));
        }

        // ---- Turning a value with the hand

        bool IValueTurner.StartTurn(int place)
        {
            Turning = true;
            // One step to undo of its own.
            _lastField = null;
            OnTurnStarted();
            if (place == PropertyPanelView.OpacityPlace)
                return true;
            SettingField field = FieldAt(place);
            View.ShowDescription(field.Description);
            _turnWords = null;
            if (field.Kind == SettingKind.Number)
                _turnStep = field.StepNow(SourceOf(field));
            else if (field.Kind != SettingKind.Choice)
                _turnWords = WordsFor(field);
            return field.HasTenths && HasTenths(field);
        }

        protected virtual void OnTurnStarted()
        {
        }

        protected virtual bool HasTenths(SettingField field) => true;

        bool IValueTurner.Turn(int place, int count, bool tenths)
        {
            if (!Turning)
                return false;
            if (count == 0)
            {
                OnTurnRests();
                return false;
            }
            if (place == PropertyPanelView.OpacityPlace)
                return TurnOpacity(count, tenths);
            SettingField field = FieldAt(place);
            object value;
            if (_turnWords != null)
            {
                int index = _turnWords.IndexOf((string)field.GetValue(SourceOf(field)) ?? "");
                value = _turnWords[Mathf.Clamp(index + count, 0, _turnWords.Count - 1)];
            }
            else
            {
                value = ChangedBy(field, copy => Turn(field, copy, count, tenths, _turnStep));
            }
            return !Equals(value, field.GetValue(SourceOf(field))) && Follow(field, value, own => value);
        }

        protected virtual void Turn(SettingField field, object copy, int count, bool tenths, float firstStep) => field.Turn(copy, count, tenths, firstStep);

        // The hand rests for a moment.
        protected virtual void OnTurnRests()
        {
        }

        // The value is what is shown, change what makes it out of the one each object has.
        protected virtual bool Follow(SettingField field, object value, Func<object, object> change)
        {
            WriteEach(field, change, true);
            return true;
        }

        void IValueTurner.EndTurn()
        {
            if (!Turning)
                return;
            OnTurnRests();
            Turning = false;
            _lastField = null;
            OnTurnEnded();
        }

        protected abstract void OnTurnEnded();

        bool TurnOpacity(int count, bool tenths)
        {
            // Files keep it as one of 256 values.
            var color = (Color)Picked.GetValue(SourceOf(Picked));
            float before = Mathf.Round(color.a * 100f) / 100f;
            float alpha = Mathf.Clamp(EditSnap.NextLine(before, tenths ? 0.01f : 0.1f, count), LeastOpacity, 1f);
            return !Mathf.Approximately(alpha, before) && Follow(Picked, WithAlpha(color, alpha), own => WithAlpha((Color)own, alpha));
        }

        // The new value of a field after something was done to a copy.
        object ChangedBy(SettingField field, Action<object> change)
        {
            object source = SourceOf(field);
            object before = field.GetValue(source);
            change(source);
            object after = field.GetValue(source);
            field.SetValue(source, before);
            return after;
        }

        void OnValue(int place)
        {
            if (!(FieldAt(place) is SettingField field))
                return;
            object source = SourceOf(field);
            string text = field.GetValue(source) as string ?? "";
            switch (field.Kind)
            {
                case SettingKind.Toggle:
                case SettingKind.Choice:
                    OnStep(place, 1);
                    break;
                case SettingKind.Number:
                    string limits = field.HasRange ? string.Format(CultureInfo.InvariantCulture, "\n{0} to {1}", field.Min, field.Max) : "";
                    Prompt.AskForNumber(field.Label + limits, field.Format(source), "OK",
                        number => Write(field, ChangedBy(field, copy => field.SetNumber(copy, number))));
                    break;
                case SettingKind.Text:
                    bool isName = IsName(field);
                    Prompt.AskForText(field.Label, text, isName ? VrbFile.MaxNameLength : LongestText, "OK", typed => Write(field, typed), isName);
                    break;
                case SettingKind.Color:
                    Picked = field;
                    Go(Page.Colors);
                    break;
                case SettingKind.Tags:
                    PickTags(field);
                    break;
                case SettingKind.Word:
                    PickWord(field, text);
                    break;
                case SettingKind.Template:
                    PickTemplate(field);
                    break;
            }
        }

        protected virtual bool IsName(SettingField field) => false;

        protected virtual void PickTemplate(SettingField field)
        {
        }

        // Written on the object, tags are its names. In a behaviour they say what counts, which can also be anything.
        void PickTags(SettingField field)
        {
            var choices = new List<Choice>();
            var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] Current() => (string[])field.GetValue(SourceOf(field)) ?? Array.Empty<string>();
            bool Has(string[] tags, string tag) => tags != null && Array.Exists(tags, other => string.Equals(other, tag, StringComparison.OrdinalIgnoreCase));
            // Each object keeps the other tags it has.
            void Toggle(string tag)
            {
                bool had = Has(Current(), tag);
                WriteEach(field, own => Has((string[])own, tag) == had ? TagFilter.Toggle((string[])own ?? Array.Empty<string>(), tag) : own);
            }
            void AddTag(string tag, string description = "")
            {
                if (!known.Add(tag))
                    return;
                choices.Add(new Choice
                {
                    Label = tag,
                    Description = description,
                    IsChosen = () => Has(Current(), tag),
                    Choose = () =>
                    {
                        Toggle(tag);
                        ShowPage();
                    },
                });
            }
            if (IsFilter(field))
            {
                AddTag(TagFilter.AnyTag, "Every object, with or without tags");
                AddTag(Pressable.PlayerTag, "The hands and the body of the player");
            }
            else
            {
                known.Add(TagFilter.AnyTag);
                known.Add(Pressable.PlayerTag);
            }
            foreach (string tag in Current())
                AddTag(tag);
            foreach (string tag in Loader.KnownTags())
                AddTag(tag);
            Ask(field.Label, choices, false, "New tag", typed =>
            {
                string tag = typed.ToLowerInvariant();
                if (!Has(Current(), tag))
                    Toggle(tag);
                AddTag(tag);
                ShowPage();
            });
        }

        void PickWord(SettingField field, string current)
        {
            var choices = new List<Choice>();
            foreach (string word in WordsFor(field))
            {
                choices.Add(new Choice
                {
                    Label = word.Length == 0 ? "None" : NameOf(field, word),
                    Description = DescriptionOf(field, word),
                    IsChosen = () => word == current,
                    Choose = () => Pick(word),
                });
            }
            void Pick(string word)
            {
                Write(field, word);
                Go(Page.Fields);
            }
            string newWord = field.Words == WordKind.Resource ? "New kind" : field.Words == WordKind.Value ? NewValue : null;
            Ask(field.Label, choices, false, newWord, newWord == null ? (Action<string>)null : typed =>
            {
                string word = typed.ToLowerInvariant();
                using (Document.Group("Add " + word))
                {
                    if (field.Words == WordKind.Value)
                        AddValue(word);
                    Write(field, word);
                }
                Go(Page.Fields);
            });
        }

        protected void AddValue(string name)
        {
            if (!Document.Data.values.ContainsKey(name))
                Document.SetValue(name, 0f);
        }

        // Everything it can be, "" for nothing first, and what it is now.
        List<string> WordsFor(SettingField field)
        {
            var words = new List<string> { "" };
            words.AddRange(CollectWords(field));
            string current = field.GetValue(SourceOf(field)) as string ?? "";
            if (!words.Contains(current))
                words.Add(current);
            return words;
        }

        protected abstract IEnumerable<string> CollectWords(SettingField field);

        // Models have names that are only for files.
        string NameOf(SettingField field, string word) =>
            field.Words == WordKind.Model ? Loader.Models.InfoOf(word)?.Name ?? ModelNames.TitleOf(word) : word;

        string DescriptionOf(SettingField field, string word) =>
            field.Words == WordKind.Model && word.Length > 0 ? Loader.Models.InfoOf(word)?.Description ?? "Its file is missing." : field.Description;

        void OnOpacity(int direction)
        {
            TurnOpacity(direction, false);
            ShowColors();
        }

        void WriteColor(Color color)
        {
            WriteEach(Picked, own => WithAlpha(color, ((Color)own).a));
            ShowColors();
        }

        static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // Presses on the same number are one step to undo, and so is a value that follows the hand.
        protected bool GoesOn(SettingField field, bool counts) =>
            counts && _lastCounted && field == _lastField && Where == _lastWhere && Document.Revision == _lastRevision;

        protected void Remember(SettingField field, bool counts)
        {
            _lastField = field;
            _lastCounted = counts;
            _lastWhere = Where;
            _lastRevision = Document.Revision;
        }

        protected void Write(SettingField field, object value)
        {
            if (HasSource && !Equals(value, field.GetValue(SourceOf(field))))
                WriteEach(field, own => value, field.Kind == SettingKind.Number);
        }
    }
}
