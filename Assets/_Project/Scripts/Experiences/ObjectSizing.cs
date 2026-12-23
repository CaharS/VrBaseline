using System.Collections.Generic;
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

        // What the size becomes when the object gets this shape: round ones have no long and short sides.
        public static Vector3 Fit(ObjectShape shape, Vector3 size)
        {
            if (shape == ObjectShape.Sphere)
                return Vector3.one * Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (shape == ObjectShape.Capsule)
                return Stretch(shape, size, 0, Mathf.Max(size.x, size.z));
            return size;
        }

        // Everything in the object grows by the same factor: parts, the places between them and the lengths in
        // settings. Weights stay, they are the author's choice.
        public static void Scale(ObjectData data, float factor)
        {
            data.size *= factor;
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition)
                    && typeof(IScaledSettings).IsAssignableFrom(definition.SettingsType))
                    entry.Value.ChangeSettings(definition, settings => ((IScaledSettings)settings).Scale(factor));
            }
            foreach (ObjectData child in data.children.Values)
            {
                child.position *= factor;
                Scale(child, factor);
            }
        }
    }
}
