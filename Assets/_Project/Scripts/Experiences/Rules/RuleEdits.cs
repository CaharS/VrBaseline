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
            SplitPath(address.Substring(0, colon), out id, out part);
            return address.Substring(colon + 1);
        }

        // "door/lock" is the part "lock" of the object "door".
        public static void SplitPath(string path, out string id, out string part)
        {
            int slash = path.IndexOf('/');
            id = slash < 0 ? path : path.Substring(0, slash);
            part = slash < 0 ? "" : path.Substring(slash + 1);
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

        // The path from the experience of what a rule calls this. owner keeps the rule and is "" for the experience.
        public static string FullPath(string owner, string target) =>
            owner.Length == 0 || target.Length > 0 && !RuleTargets.IsObject(target) ? target : target.Length == 0 ? owner : owner + "/" + target;

        // Whether it is about an object, something set off or the player, and not only about a number or the time.
        public static bool HasTarget(RuleStep step)
        {
            switch (step)
            {
                case ActionData action:
                    return action.kind <= ActionKind.Set || action.kind >= ActionKind.Show && action.kind <= ActionKind.Write;
                case ConditionData condition:
                    return condition.kind == ConditionKind.Value && condition.value.Length == 0;
                case TriggerData trigger:
                    return trigger.kind == TriggerKind.Event || trigger.kind >= TriggerKind.Value && trigger.value.Length == 0;
                default:
                    return false;
            }
        }

        // The same rule for the experience to keep instead of an object.
        public static RuleData Detached(RuleData rule, string owner)
        {
            RuleData copy = Copy(rule);
            foreach (RuleStep step in copy.Steps)
            {
                if (HasTarget(step))
                    step.target = FullPath(owner, step.target);
                if (step is ActionData action && action.kind == ActionKind.Move)
                    action.to = FullPath(owner, action.to);
            }
            return copy;
        }

        public static RuleData Copy(RuleData rule) => ExperienceJson.To<RuleData>(ExperienceJson.From(rule));
    }
}
