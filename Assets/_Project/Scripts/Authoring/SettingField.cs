using System;
using System.Globalization;
using System.Reflection;

namespace VrBaseline.Authoring
{
    // One editable leaf field of a settings object, addressed by its field path from the root.
    public sealed class SettingField
    {
        const string On = "On";
        const string Off = "Off";

        readonly FieldInfo[] _path;
        readonly FieldInfo _field;
        readonly Array _choiceValues;
        readonly string[] _choiceLabels;

        internal SettingField(FieldInfo[] path, SettingKind kind, float min, float max, float step, bool hasRange)
        {
            _path = path;
            _field = path[path.Length - 1];
            Name = _field.Name;
            Label = SettingsSchema.Nicify(_field.Name);
            Kind = kind;
            Min = min;
            Max = max;
            Step = step;
            HasRange = hasRange;
            IsInteger = _field.FieldType == typeof(int);

            if (kind == SettingKind.Choice)
            {
                _choiceValues = Enum.GetValues(_field.FieldType);
                _choiceLabels = new string[_choiceValues.Length];
                for (int i = 0; i < _choiceLabels.Length; i++)
                    _choiceLabels[i] = SettingsSchema.Nicify(_choiceValues.GetValue(i).ToString());
            }
        }

        public string Name { get; }
        public string Label { get; }
        public SettingKind Kind { get; }
        public float Min { get; }
        public float Max { get; }
        public float Step { get; }
        public bool HasRange { get; }
        public bool IsInteger { get; }

        public object GetValue(object root) => _field.GetValue(Owner(root));

        // Toggle flips, Choice cycles, Number steps; direction is +1 or -1.
        public void Change(object root, int direction)
        {
            object owner = Owner(root);
            switch (Kind)
            {
                case SettingKind.Toggle:
                    _field.SetValue(owner, !(bool)_field.GetValue(owner));
                    break;
                case SettingKind.Choice:
                    int count = _choiceValues.Length;
                    int index = (ChoiceIndex(_field.GetValue(owner)) + direction + count) % count;
                    _field.SetValue(owner, _choiceValues.GetValue(index));
                    break;
                case SettingKind.Number:
                    double current = Convert.ToDouble(_field.GetValue(owner), CultureInfo.InvariantCulture);
                    double next = Math.Round(Math.Round(current / Step) * Step + direction * Step, 4);
                    if (HasRange)
                        next = Math.Max(Min, Math.Min(Max, next));
                    if (IsInteger)
                        _field.SetValue(owner, (int)Math.Round(next));
                    else
                        _field.SetValue(owner, (float)next);
                    break;
            }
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
                default:
                    return Convert.ToDouble(value, CultureInfo.InvariantCulture).ToString("0.##", CultureInfo.InvariantCulture);
            }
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
