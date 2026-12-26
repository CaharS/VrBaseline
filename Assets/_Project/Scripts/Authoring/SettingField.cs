using System;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;
using VrBaseline.Experiences.Models;

namespace VrBaseline.Authoring
{
    // One editable leaf field of a settings object, addressed by its field path from the root. Each number of a
    // vector is a field of its own.
    public sealed class SettingField
    {
        const string On = "On";
        const string Off = "Off";
        const string Nothing = "None";
        // A step follows the size of the number, but never gets this much smaller than the usual one.
        const float FinestStep = 0.01f;
        // How much larger steps get while a number is turned up. More would end in absurd ones.
        const float MostGrowth = 10f;

        readonly FieldInfo[] _path;
        readonly FieldInfo _field;
        readonly Array _choiceValues;
        readonly string[] _choiceLabels;
        readonly bool _fixedStep;

        internal SettingField(FieldInfo[] path, SettingKind kind, int axis = -1)
        {
            _path = path;
            _field = path[path.Length - 1];
            Name = _field.Name;
            Axis = axis;
            Label = _field.GetCustomAttribute<InspectorNameAttribute>()?.displayName ?? SettingsSchema.Nicify(_field.Name);
            if (axis >= 0)
                Label = _field.GetCustomAttribute<AxisNamesAttribute>()?[axis] ?? Label + " " + "XYZ"[axis];
            Description = _field.GetCustomAttribute<TooltipAttribute>()?.tooltip ?? "";
            Kind = kind;
            Words = _field.GetCustomAttribute<WordAttribute>()?.Kind ?? default;
            HasAlpha = _field.GetCustomAttribute<ColorUsageAttribute>()?.showAlpha ?? true;

            if (kind == SettingKind.Choice)
            {
                _choiceValues = Enum.GetValues(_field.FieldType);
                _choiceLabels = new string[_choiceValues.Length];
                for (int i = 0; i < _choiceLabels.Length; i++)
                    _choiceLabels[i] = SettingsSchema.Nicify(_choiceValues.GetValue(i).ToString());
            }
        }

        internal SettingField(FieldInfo[] path, float min, float max, float step, bool fixedStep, int axis = -1) : this(path, SettingKind.Number, axis)
        {
            Min = min;
            Max = max;
            Step = step;
            HasRange = min > float.MinValue && max < float.MaxValue;
            IsInteger = _field.FieldType == typeof(int);
            _fixedStep = fixedStep || IsInteger;
        }

        public string Name { get; }
        // Which number of a vector; -1 for anything else.
        public int Axis { get; }
        public string Label { get; }
        public string Description { get; }
        public SettingKind Kind { get; }
        public WordKind Words { get; }
        // Of a colour: whether it can be see-through.
        public bool HasAlpha { get; }
        public float Min { get; }
        public float Max { get; }
        public float Step { get; }
        public bool HasRange { get; }
        public bool IsInteger { get; }

        public object GetValue(object root)
        {
            object value = _field.GetValue(Owner(root));
            return Axis < 0 ? value : ((Vector3)value)[Axis];
        }

        // Of the type GetValue returns. A list is replaced, so it can be shared.
        public void SetValue(object root, object value)
        {
            object owner = Owner(root);
            if (Axis >= 0)
            {
                var vector = (Vector3)_field.GetValue(owner);
                vector[Axis] = (float)value;
                value = vector;
            }
            _field.SetValue(owner, value);
        }

        // The closest number that is allowed here.
        public void SetNumber(object root, double number)
        {
            number = Math.Max(Min, Math.Min(Max, Math.Round(number, 4)));
            if (IsInteger)
                SetValue(root, (int)Math.Round(number));
            else
                SetValue(root, (float)number);
        }

        // Toggle flips, Choice cycles, Number steps; direction is +1 or -1. The others are picked and not stepped through.
        public void Change(object root, int direction)
        {
            switch (Kind)
            {
                case SettingKind.Toggle:
                    SetValue(root, !(bool)GetValue(root));
                    break;
                case SettingKind.Choice:
                    int count = _choiceValues.Length;
                    int index = (ChoiceIndex(GetValue(root)) + direction + count) % count;
                    SetValue(root, _choiceValues.GetValue(index));
                    break;
                case SettingKind.Number:
                    double current = Convert.ToDouble(GetValue(root), CultureInfo.InvariantCulture);
                    float step = StepAt((float)current);
                    SetNumber(root, Math.Round(current / step) * step + direction * step);
                    break;
            }
        }

        public bool HasTenths => Kind == SettingKind.Number && !IsInteger;

        // Of a number, as large as it is now.
        public float StepNow(object root) => StepAt(Convert.ToSingle(GetValue(root), CultureInfo.InvariantCulture));

        // As Change, but by several at once, to tidy multiples of the step and never beyond the last choice. Steps
        // shrink with the number, and without the one it started with it would never get past 0.
        public void Turn(object root, int count, bool tenths, float firstStep)
        {
            if (Kind == SettingKind.Choice)
            {
                int index = ChoiceIndex(GetValue(root));
                // An object of no shape is gone. That takes a press of its own.
                int first = index > 0 && _choiceLabels[0] == Nothing ? 1 : 0;
                SetValue(root, _choiceValues.GetValue(Mathf.Clamp(index + count, first, _choiceValues.Length - 1)));
                return;
            }
            float step = Mathf.Clamp(StepNow(root), firstStep, firstStep * MostGrowth) * (tenths ? 0.1f : 1f);
            SetNumber(root, EditSnap.NextLine(Convert.ToSingle(GetValue(root), CultureInfo.InvariantCulture), step, count));
        }

        public string Format(object root)
        {
            object value = GetValue(root);
            switch (Kind)
            {
                case SettingKind.Toggle:
                    return (bool)value ? On : Off;
                case SettingKind.Choice:
                    return _choiceLabels[ChoiceIndex(value)];
                case SettingKind.Number:
                    return Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("0.###", CultureInfo.InvariantCulture);
                case SettingKind.Color:
                    float alpha = ((Color)value).a;
                    return HasAlpha && alpha < 1f ? Mathf.RoundToInt(alpha * 100f) + "%" : "";
                case SettingKind.Tags:
                    var tags = (string[])value;
                    return tags == null || tags.Length == 0 ? Nothing : string.Join(", ", tags);
                case SettingKind.Word when Words == WordKind.Model && !string.IsNullOrEmpty((string)value):
                    return ModelNames.TitleOf((string)value);
                default:
                    return string.IsNullOrEmpty((string)value) ? Nothing : (string)value;
            }
        }

        // A tenth of the number, so that 0.02 and 200 can both be changed with a few presses.
        float StepAt(float value)
        {
            float size = Mathf.Abs(value);
            return _fixedStep || size < 1e-5f ? Step : Mathf.Max(SettingsSchema.NiceStep(size / 10f), Step * FinestStep);
        }

        int ChoiceIndex(object value)
        {
            for (int i = 0; i < _choiceValues.Length; i++)
            {
                if (_choiceValues.GetValue(i).Equals(value))
                    return i;
            }
            return 0;
        }

        object Owner(object root)
        {
            object owner = root;
            for (int i = 0; i < _path.Length - 1; i++)
            {
                FieldInfo parent = _path[i];
                object child = parent.GetValue(owner);
                if (child == null)
                {
                    child = Activator.CreateInstance(parent.FieldType);
                    parent.SetValue(owner, child);
                }
                owner = child;
            }
            return owner;
        }
    }
}
