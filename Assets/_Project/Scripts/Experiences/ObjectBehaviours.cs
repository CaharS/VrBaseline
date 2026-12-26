using System.Collections.Generic;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // Puts behaviours on objects so that they work together: one that decides how the object moves takes the
    // place of the one before, and one that needs another brings it along.
    public static class ObjectBehaviours
    {
        // Null when nothing speaks against it.
        public static string WhyNot(BehaviourDefinition wanted, ObjectData data, bool isPart)
        {
            if (!isPart)
                return null;
            if (wanted.Motion == ObjectMotion.Free)
                return "Only a whole object can move freely, not one of its parts";
            BehaviourDefinition needed = MissingFor(wanted, data);
            return needed != null && needed.Motion == ObjectMotion.Free ? $"Needs {needed.Name}, which only a whole object can be" : null;
        }

        // What it has to be put together with to do anything; null when that is there or it needs nothing.
        public static BehaviourDefinition MissingFor(BehaviourDefinition behaviour, ObjectData data)
        {
            if (behaviour.Needs.Count == 0)
                return null;
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (!entry.Value.enabled)
                    continue;
                string type = entry.Value.TypeFor(entry.Key);
                for (int i = 0; i < behaviour.Needs.Count; i++)
                {
                    if (behaviour.Needs[i] == type)
                        return null;
                }
            }
            return BehaviourCatalog.TryGet(behaviour.Needs[0], out BehaviourDefinition needed) ? needed : null;
        }

        // Adds it, or switches it on again when it is already there. Returns the names of what was switched off for it.
        public static List<string> Add(ObjectData data, BehaviourDefinition wanted)
        {
            string key = KeyOf(data, wanted.Id);
            if (key == null)
            {
                key = wanted.Id;
                data.behaviours[key] = new BehaviourData { version = wanted.Version };
            }
            return SwitchOn(data, key, wanted);
        }

        public static List<string> SwitchOn(ObjectData data, string key, BehaviourDefinition definition)
        {
            var replaced = new List<string>();
            data.behaviours[key].enabled = true;
            if (definition.Motion != ObjectMotion.Any)
            {
                foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
                {
                    if (entry.Key == key || !entry.Value.enabled
                        || !BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition other) || other.Motion == ObjectMotion.Any)
                        continue;
                    entry.Value.enabled = false;
                    replaced.Add(other.Name);
                }
            }
            BehaviourDefinition needed = MissingFor(definition, data);
            if (needed != null)
                replaced.AddRange(Add(data, needed));
            return replaced;
        }

        // With a body of its own, which only a whole object can have.
        public static bool MovesFreely(ObjectData data)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (entry.Value.enabled && IsFree(entry))
                    return true;
            }
            return false;
        }

        // It is carried along now. What moved it by itself is only off, for when it is an object again.
        public static void MakePart(ObjectData data)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
                entry.Value.enabled &= !IsFree(entry);
        }

        // It is an object now, and moves like one if it did before or the object it was a part of did. That one can be null.
        public static void MakeWhole(ObjectData data, ObjectData from)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (entry.Value.enabled && BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition) && definition.Motion != ObjectMotion.Any)
                    return;
            }
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (!IsFree(entry))
                    continue;
                entry.Value.enabled = true;
                return;
            }
            if (from == null)
                return;
            foreach (KeyValuePair<string, BehaviourData> entry in from.behaviours)
            {
                if (entry.Value.enabled && IsFree(entry) && !data.behaviours.ContainsKey(entry.Key))
                    data.behaviours.Add(entry.Key, ExperienceJson.To<BehaviourData>(ExperienceJson.From(entry.Value)));
            }
        }

        static bool IsFree(KeyValuePair<string, BehaviourData> entry) =>
            BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition) && definition.Motion == ObjectMotion.Free;

        static string KeyOf(ObjectData data, string type)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (entry.Value.TypeFor(entry.Key) == type)
                    return entry.Key;
            }
            return null;
        }
    }
}
