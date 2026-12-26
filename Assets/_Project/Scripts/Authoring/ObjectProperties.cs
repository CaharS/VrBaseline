using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // What the property panel offers for an object apart from its behaviours, and what else a change needs.
    // An object can be taken as a whole or part by part: a table is brown because its top and its legs are, so
    // painting the whole table changes every part that looks the same as the first one and leaves the others.
    public static class ObjectProperties
    {
        public enum Group
        {
            Look,
            Place,
            Physics,
        }

        static readonly HashSet<string> s_PerShape = new HashSet<string>
        {
            nameof(ObjectData.color), nameof(ObjectData.material), nameof(ObjectData.solid),
            nameof(PhysicsData.bounciness), nameof(PhysicsData.friction), nameof(PhysicsData.absorbs),
        };

        static readonly IReadOnlyList<SettingField>[] s_Groups =
        {
            SettingsSchema.Pick(typeof(ObjectData), "name", "enabled", "shape", "model", "color", "material", "solid", "tags"),
            SettingsSchema.Pick(typeof(ObjectData), "position", "rotation", "size"),
            SettingsSchema.Pick(typeof(ObjectData), "physics.mass", "physics.bounciness", "physics.friction", "physics.absorbs", "physics.eco"),
        };

        // Only what makes a difference. Several objects at once share what is not about one of them.
        public static List<SettingField> FieldsOf(Group group, ObjectData data, bool isPart, bool several)
        {
            var fields = new List<SettingField>();
            foreach (SettingField field in s_Groups[(int)group])
            {
                if (Offers(field, data, isPart, several))
                    fields.Add(field);
            }
            return fields;
        }

        static bool Offers(SettingField field, ObjectData data, bool isPart, bool several)
        {
            if (s_PerShape.Contains(field.Name))
                return (isPart ? data.shape != ObjectShape.None ? data : null : MainPart(data)) != null;
            switch (field.Name)
            {
                case nameof(ObjectData.name):
                    return !isPart && !several;
                case nameof(ObjectData.enabled):
                    return isPart;
                case nameof(ObjectData.shape):
                case nameof(ObjectData.model):
                    return !several && (isPart || data.children.Count == 0);
                case nameof(ObjectData.position):
                case nameof(ObjectData.rotation):
                    return !several;
                case nameof(ObjectData.size):
                    return !several && ObjectSizing.IsSingleShape(data);
                // Tags, weight and rest are those of the whole object.
                default:
                    return !isPart;
            }
        }

        // Where the value shown for this field is: of an object made of parts it is what most of it looks like.
        public static ObjectData SourceOf(SettingField field, ObjectData data, bool isPart) =>
            !isPart && s_PerShape.Contains(field.Name) ? MainPart(data) ?? data : data;

        public static void Write(ObjectData data, SettingField field, object value, bool isPart)
        {
            if (!isPart && s_PerShape.Contains(field.Name))
            {
                ObjectData main = MainPart(data);
                if (main != null)
                    WriteAlike(data, field, field.GetValue(main), value);
                return;
            }
            if (field.Name == nameof(ObjectData.model))
            {
                WriteModel(data, (string)value);
                return;
            }
            Vector3 size = data.size;
            field.SetValue(data, value);
            if (field.Name == nameof(ObjectData.size))
                data.size = ObjectSizing.Stretch(data.shape, size, field.Axis, data.size[field.Axis]);
            else if (field.Name == nameof(ObjectData.shape))
                data.size = ObjectSizing.Fit(data.shape, size);
        }

        // The object looks like it, or like a plain box again.
        static void WriteModel(ObjectData data, string model)
        {
            data.model = model;
            if (model.Length == 0)
            {
                if (data.shape == ObjectShape.Model)
                    data.shape = ObjectShape.Cube;
                return;
            }
            if (data.shape == ObjectShape.Model)
                return;
            data.shape = ObjectShape.Model;
            // It brings its own colours.
            data.color = Color.white;
            data.material = "";
        }

        // As long as it was, with the sides of the model.
        public static void FitToModel(ObjectData data, Vector3 size)
        {
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            float wanted = Mathf.Max(data.size.x, Mathf.Max(data.size.y, data.size.z));
            if (longest > 0f && wanted > 0f)
                data.size = Vector3.Max(size * (wanted / longest), Vector3.one * ObjectSizing.Shortest);
        }

        static void WriteAlike(ObjectData data, SettingField field, object before, object value)
        {
            if (data.shape != ObjectShape.None && Equals(field.GetValue(data), before))
                field.SetValue(data, value);
            foreach (ObjectData child in data.children.Values)
                WriteAlike(child, field, before, value);
        }

        // The first one that has a shape; null when nothing has.
        static ObjectData MainPart(ObjectData data)
        {
            if (!data.enabled)
                return null;
            if (data.shape != ObjectShape.None)
                return data;
            foreach (ObjectData child in data.children.Values)
            {
                ObjectData found = MainPart(child);
                if (found != null)
                    return found;
            }
            return null;
        }
    }
}
