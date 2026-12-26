using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;

namespace VrBaseline.Authoring
{
    // Builds editable fields from a settings type by reflection, so new serialized fields show up in
    // in-headset panels without UI work. Nested [Serializable] classes become their own sections.
    public static class SettingsSchema
    {
        const int MaxDepth = 4;
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static readonly Dictionary<Type, IReadOnlyList<SettingSection>> Cache = new Dictionary<Type, IReadOnlyList<SettingSection>>();

        public static IReadOnlyList<SettingSection> Build(Type rootType)
        {
            if (Cache.TryGetValue(rootType, out IReadOnlyList<SettingSection> cached))
                return cached;

            var sections = new List<SettingSection>();
            Collect(rootType, Array.Empty<FieldInfo>(), Nicify(rootType.Name), sections, 0);
            Cache[rootType] = sections;
            return sections;
        }

        public static string Nicify(string name)
        {
            var builder = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '_')
                    continue;
                if (builder.Length > 0 && i > 0 && (char.IsUpper(c) && !char.IsUpper(name[i - 1])
                                                   || char.IsDigit(c) && !char.IsDigit(name[i - 1])))
                    builder.Append(' ');
                builder.Append(builder.Length == 0 ? char.ToUpperInvariant(c) : c);
            }
            return builder.ToString();
        }

        static void Collect(Type type, FieldInfo[] parentPath, string title, List<SettingSection> sections, int depth)
        {
            object defaults = CreateDefault(type);
            SettingSection section = null;

            foreach (FieldInfo field in type.GetFields(Fields))
            {
                if (!IsSerialized(field))
                    continue;

                FieldInfo[] path = Append(parentPath, field);
                Type fieldType = field.FieldType;

                if (IsNestedSettings(fieldType))
                {
                    if (depth < MaxDepth)
                        Collect(fieldType, path, Nicify(field.Name), sections, depth + 1);
                    continue;
                }

                IReadOnlyList<SettingField> settings = Create(field, path, defaults);
                if (settings.Count == 0)
                    continue;

                if (section == null)
                {
                    section = new SettingSection(title);
                    sections.Add(section);
                }
                foreach (SettingField setting in settings)
                    section.Add(setting);
            }
        }

        // The fields at these paths, such as "color" and "physics.mass", in this order.
        public static IReadOnlyList<SettingField> Pick(Type rootType, params string[] paths)
        {
            var picked = new List<SettingField>();
            foreach (string path in paths)
            {
                Type type = rootType;
                FieldInfo[] fields = Array.Empty<FieldInfo>();
                object defaults = null;
                foreach (string name in path.Split('.'))
                {
                    defaults = CreateDefault(type);
                    FieldInfo field = type.GetField(name, Fields) ?? throw new ArgumentException($"{type.Name} has no field '{name}'.");
                    fields = Append(fields, field);
                    type = field.FieldType;
                }
                picked.AddRange(Create(fields[fields.Length - 1], fields, defaults));
            }
            return picked;
        }

        // None for a type that cannot be edited, three for a vector.
        static IReadOnlyList<SettingField> Create(FieldInfo field, FieldInfo[] path, object defaults)
        {
            Type type = field.FieldType;
            if (type == typeof(bool))
                return new[] { new SettingField(path, SettingKind.Toggle) };
            if (type.IsEnum)
                return new[] { new SettingField(path, SettingKind.Choice) };
            if (type == typeof(Color))
                return new[] { new SettingField(path, SettingKind.Color) };
            if (type == typeof(string[]))
                return new[] { new SettingField(path, SettingKind.Tags) };
            if (type == typeof(string))
                return new[] { new SettingField(path, field.IsDefined(typeof(TemplateIdAttribute)) ? SettingKind.Template
                    : field.IsDefined(typeof(WordAttribute)) ? SettingKind.Word : SettingKind.Text) };

            object initial = defaults != null ? field.GetValue(defaults) : null;
            if (type == typeof(Vector3))
            {
                Vector3 vector = initial != null ? (Vector3)initial : Vector3.zero;
                var names = field.GetCustomAttribute<AxisNamesAttribute>();
                var numbers = new List<SettingField>();
                for (int axis = 0; axis < 3; axis++)
                {
                    if (names == null || names[axis] != null)
                        numbers.Add(CreateNumber(field, path, vector[axis], axis));
                }
                return numbers;
            }
            if (type == typeof(float) || type == typeof(int))
                return new[] { CreateNumber(field, path, initial != null ? Convert.ToSingle(initial, CultureInfo.InvariantCulture) : 0f, -1) };
            return Array.Empty<SettingField>();
        }

        static SettingField CreateNumber(FieldInfo field, FieldInfo[] path, float initial, int axis)
        {
            var range = field.GetCustomAttribute<RangeAttribute>();
            var smallest = field.GetCustomAttribute<MinAttribute>();
            var wanted = field.GetCustomAttribute<StepAttribute>();
            float step = wanted != null ? wanted.Size
                : range != null ? NiceStep((range.max - range.min) / 20f)
                : NiceStep(Mathf.Max(Mathf.Abs(initial), 1f) / 10f);
            if (field.FieldType == typeof(int))
                step = Mathf.Max(1f, Mathf.Round(step));
            return new SettingField(path, range != null ? range.min : smallest != null ? smallest.min : float.MinValue,
                range != null ? range.max : float.MaxValue, step, wanted != null || range != null, axis);
        }

        // Rounds to 1, 2 or 5 times a power of ten.
        internal static float NiceStep(float raw)
        {
            if (raw <= 0f)
                return 1f;
            float magnitude = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(raw)));
            float fraction = raw / magnitude;
            float nice = fraction < 1.5f ? 1f : fraction < 3.5f ? 2f : fraction < 7.5f ? 5f : 10f;
            return nice * magnitude;
        }

        static bool IsSerialized(FieldInfo field)
        {
            if (field.IsInitOnly || field.IsLiteral || field.IsDefined(typeof(HideInInspector)))
                return false;
            return field.IsPublic ? !field.IsNotSerialized : field.IsDefined(typeof(SerializeField));
        }

        static bool IsNestedSettings(Type type) =>
            type.IsClass && type != typeof(string) && !type.IsArray && type.IsSerializable
            && !typeof(UnityEngine.Object).IsAssignableFrom(type) && !type.IsGenericType;

        static object CreateDefault(Type type)
        {
            try
            {
                return Activator.CreateInstance(type);
            }
            catch (MissingMethodException)
            {
                return null;
            }
        }

        static FieldInfo[] Append(FieldInfo[] path, FieldInfo field)
        {
            var result = new FieldInfo[path.Length + 1];
            Array.Copy(path, result, path.Length);
            result[path.Length] = field;
            return result;
        }
    }
}
