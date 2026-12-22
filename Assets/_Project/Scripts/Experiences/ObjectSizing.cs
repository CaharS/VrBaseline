using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // Changes the size of objects in their data. A single shape can be stretched along one axis; an object made
    // of parts only grows as a whole, or its parts would no longer fit together.
    public static class ObjectSizing
    {
        public const float Shortest = 0.01f;
        public const float Longest = 1000f;

        public static bool IsSingleShape(ObjectData data)
        {
            if (data.shape == ObjectShape.None)
                return false;
            foreach (ObjectData child in data.children.Values)
            {
                if (child.enabled)
                    return false;
            }
            return true;
        }

        // The size with one side changed. Round shapes keep round, so sides that belong together change together.
        public static Vector3 Stretch(ObjectShape shape, Vector3 size, int axis, float length)
        {
            length = Mathf.Clamp(length, Shortest, Longest);
            if (shape == ObjectShape.Sphere)
                return size * (length / Mathf.Max(size[axis], Shortest));
            if (shape == ObjectShape.Capsule && axis != 1)
                return new Vector3(length, size.y, length);
            size[axis] = length;
            return size;
        }

        // Everything in the object grows by the same factor: parts, the places between them and the lengths in
        // settings. Weights stay, they are the author's choice.
        public static void Scale(ObjectData data, float factor)
        {
            data.size *= factor;
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
                ScaleSettings(entry.Value, entry.Value.TypeFor(entry.Key), factor);
            foreach (ObjectData child in data.children.Values)
            {
                child.position *= factor;
                Scale(child, factor);
            }
        }

        // Only what changed is written: settings this version does not know must survive.
        static void ScaleSettings(BehaviourData behaviour, string type, float factor)
        {
            if (!BehaviourCatalog.TryGet(type, out BehaviourDefinition definition)
                || !typeof(IScaledSettings).IsAssignableFrom(definition.SettingsType))
                return;
            JObject written = behaviour.settings ?? new JObject();
            object settings = ExperienceJson.To(written, definition.SettingsType);
            JObject before = ExperienceJson.From(settings);
            ((IScaledSettings)settings).Scale(factor);
            var changed = (JObject)written.DeepClone();
            foreach (JProperty property in ExperienceJson.From(settings).Properties())
            {
                if (!JToken.DeepEquals(before[property.Name], property.Value))
                    changed[property.Name] = property.Value.DeepClone();
            }
            behaviour.settings = changed;
        }
    }
}
