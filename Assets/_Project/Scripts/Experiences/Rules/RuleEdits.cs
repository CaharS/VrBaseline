using System;
using System.Collections.Generic;

namespace VrBaseline.Experiences.Rules
{
    // What becomes of rules when the objects they are about are deleted or copied. Rules are never changed in place.
    static class RuleEdits
    {
        // Returns the key. "door/lock:open" is the rule "open" of the part "lock" of the object "door".
        public static string Split(string address, out string id, out string part)
        {
            int colon = address.LastIndexOf(':');
            string owner = address.Substring(0, colon);
            int slash = owner.IndexOf('/');
            id = slash < 0 ? owner : owner.Substring(0, slash);
            part = slash < 0 ? "" : owner.Substring(slash + 1);
            return address.Substring(colon + 1);
        }

        public static bool IsAbout(RuleData rule, ICollection<string> ids)
        {
            foreach (RuleStep step in rule.Steps)
            {
                if (IsAbout(step, ids))
                    return true;
            }
            return false;
        }

        // A place it moves something to counts as well.
        public static bool IsAbout(RuleStep step, ICollection<string> ids) =>
            step.target.Length > 0 && ids.Contains(ExperienceDocument.ObjectOf(step.target))
            || step is ActionData action && action.to.Length > 0 && ids.Contains(ExperienceDocument.ObjectOf(action.to));

        // Null when nothing sets it off any more, or there is nothing left to do.
        public static RuleData Without(RuleData rule, ICollection<string> ids)
        {
            RuleData rest = Copy(rule);
            rest.when = Array.FindAll(rest.when, step => !IsAbout(step, ids));
            rest.conditions = Array.FindAll(rest.conditions, step => !IsAbout(step, ids));
            rest.actions = Array.FindAll(rest.actions, step => !IsAbout(step, ids));
            return rest.when.Length > 0 && rest.actions.Length > 0 ? rest : null;
        }

        // Null when none of the copied objects sets it off. Otherwise the copies set off the same rule, or a new one
        // when it is also about what happens to the copied object itself.
        public static RuleData ForCopies(RuleData rule, IReadOnlyDictionary<string, string> copies, out bool isNew)
        {
            isNew = false;
            var ids = new HashSet<string>(copies.Keys);
            RuleData copy = Copy(rule);
            TriggerData[] triggers = Array.FindAll(copy.when, step => IsAbout(step, ids));
            if (triggers.Length == 0)
                return null;
            foreach (TriggerData trigger in triggers)
                Rename(trigger, copies);
            foreach (ConditionData condition in copy.conditions)
                isNew |= Rename(condition, copies);
            foreach (ActionData action in copy.actions)
                isNew |= Rename(action, copies);
            if (isNew)
            {
                copy.when = triggers;
                return copy;
            }
            var all = new List<TriggerData>(rule.when);
            all.AddRange(triggers);
            copy.when = all.ToArray();
            return copy;
        }

        static bool Rename(RuleStep step, IReadOnlyDictionary<string, string> copies)
        {
            bool renamed = Rename(ref step.target, copies);
            return step is ActionData action && Rename(ref action.to, copies) || renamed;
        }

        static bool Rename(ref string path, IReadOnlyDictionary<string, string> copies)
        {
            string id = ExperienceDocument.ObjectOf(path);
            if (id.Length == 0 || !copies.TryGetValue(id, out string copy))
                return false;
            path = copy + path.Substring(id.Length);
            return true;
        }

        public static RuleData Copy(RuleData rule) => ExperienceJson.To<RuleData>(ExperienceJson.From(rule));
    }
}
