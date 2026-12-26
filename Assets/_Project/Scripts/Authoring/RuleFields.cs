using System.Collections.Generic;
using VrBaseline.Experiences.Rules;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // The settings of a line of a rule that mean something for what it does. The same setting is always the same object.
    public static class RuleFields
    {
        static readonly Dictionary<string, SettingField> s_Fields = new Dictionary<string, SettingField>();

        // brings: something else causes what it is about, and the line can ask what it was. isSwitch: it is only ever on or
        // off, which the line already says.
        public static List<SettingField> Of(RuleStep step, bool brings, bool isSwitch)
        {
            switch (step)
            {
                case TriggerData trigger:
                    return Pick(trigger, NamesFor(trigger, brings, isSwitch));
                case ConditionData condition:
                    return Pick(condition, NamesFor(condition, isSwitch));
                default:
                    return Pick(step, NamesFor((ActionData)step, isSwitch));
            }
        }

        static string[] NamesFor(TriggerData trigger, bool brings, bool isSwitch)
        {
            switch (trigger.kind)
            {
                case TriggerKind.Event when brings:
                    return new[] { nameof(TriggerData.tags) };
                case TriggerKind.Every:
                    return new[] { nameof(TriggerData.seconds) };
                case TriggerKind.Value when !isSwitch:
                    return new[] { nameof(TriggerData.comparison), nameof(TriggerData.number) };
                default:
                    return new string[0];
            }
        }

        static string[] NamesFor(ConditionData condition, bool isSwitch)
        {
            if (condition.kind == ConditionKind.Chance)
                return new[] { nameof(ConditionData.chance) };
            return isSwitch ? new string[0] : new[] { nameof(ConditionData.comparison), nameof(ConditionData.number), nameof(ConditionData.than) };
        }

        static string[] NamesFor(ActionData action, bool isSwitch)
        {
            switch (action.kind)
            {
                case ActionKind.Set when !isSwitch:
                    return new[] { nameof(ActionData.number), nameof(ActionData.from) };
                case ActionKind.Value:
                    return action.change == ValueChange.Stop ? new[] { nameof(ActionData.change) }
                        : new[] { nameof(ActionData.change), nameof(ActionData.number), nameof(ActionData.from) };
                case ActionKind.Wait:
                    return new[] { nameof(ActionData.seconds) };
                case ActionKind.Push:
                    return new[] { nameof(ActionData.direction), nameof(ActionData.speed) };
                case ActionKind.Paint:
                    return new[] { nameof(ActionData.color) };
                case ActionKind.Write:
                case ActionKind.Finish:
                    return new[] { nameof(ActionData.text) };
                case ActionKind.Edges:
                    return action.edges == ViewEdges.None ? new[] { nameof(ActionData.edges) }
                        : new[] { nameof(ActionData.edges), nameof(ActionData.strength), nameof(ActionData.lasts) };
                case ActionKind.Filter:
                    return action.filter == ViewFilter.None ? new[] { nameof(ActionData.filter) }
                        : new[] { nameof(ActionData.filter), nameof(ActionData.strength), nameof(ActionData.lasts) };
                case ActionKind.Vibrate:
                    return new[] { nameof(ActionData.strength), nameof(ActionData.seconds) };
                default:
                    return new string[0];
            }
        }

        static List<SettingField> Pick(RuleStep step, string[] names)
        {
            var fields = new List<SettingField>();
            foreach (string name in names)
            {
                string key = step.GetType().Name + "." + name;
                if (!s_Fields.TryGetValue(key, out SettingField field))
                    s_Fields[key] = field = SettingsSchema.Pick(step.GetType(), name)[0];
                fields.Add(field);
            }
            return fields;
        }
    }
}
