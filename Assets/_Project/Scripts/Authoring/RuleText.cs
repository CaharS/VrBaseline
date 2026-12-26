using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Says rules in words: "Goal gets ball in it", "score + 1".
    public sealed class RuleText
    {
        const string Something = "something";

        readonly Func<string, ObjectData> _find;
        readonly Func<string, string> _nameOf;

        // Both take the id of a placed object. find may return null.
        public RuleText(Func<string, ObjectData> find, Func<string, string> nameOf)
        {
            _find = find;
            _nameOf = nameOf;
        }

        public string When(string address, RuleData rule) =>
            rule.when.Length == 0 ? "Nothing sets it off yet" : "When " + string.Join(" or ", Array.ConvertAll(rule.when, step => Say(address, step)));

        // "" when nothing has to hold.
        public string If(string address, RuleData rule) =>
            rule.conditions.Length == 0 ? "" : "if " + string.Join(rule.any ? " or " : " and ", Array.ConvertAll(rule.conditions, step => Say(address, step)));

        public string Do(string address, RuleData rule) =>
            rule.actions.Length == 0 ? "Does nothing yet" : string.Join(rule.random ? " or " : ", ", Array.ConvertAll(rule.actions, step => Say(address, step)));

        public string Say(string address, RuleStep step) =>
            step is TriggerData trigger ? Say(address, trigger) : step is ConditionData condition ? Say(address, condition) : Say(address, (ActionData)step);

        string Say(string address, TriggerData trigger)
        {
            switch (trigger.kind)
            {
                case TriggerKind.Start:
                    return "the game starts";
                case TriggerKind.Every:
                    return $"{Seconds(trigger.seconds)} pass, again and again";
                case TriggerKind.Change:
                    return trigger.value.Length > 0 ? $"{trigger.value} changes" : $"{NameOf(address, trigger.target)}: {Short(LabelOf(address, trigger))} changes";
                case TriggerKind.Value:
                    return Compared(address, trigger, trigger.comparison, Number(trigger.number));
                default:
                    return $"{NameOf(address, trigger.target)} {WithTags(LabelOf(address, trigger), TagsOf(address, trigger))}";
            }
        }

        string Say(string address, ConditionData condition) => condition.kind == ConditionKind.Chance
            ? $"by chance, {Number(condition.chance)}%"
            : Compared(address, condition, condition.comparison, condition.than.Length > 0 ? condition.than : Number(condition.number));

        string Compared(string address, RuleStep step, Comparison comparison, string number)
        {
            if (step.value.Length > 0)
                return $"{step.value} is{InWords(comparison)} {number}";
            PortInfo? port = PortOf(address, step);
            string name = NameOf(address, step.target);
            if (port.HasValue && port.Value.IsSwitch)
                return $"{name} {(comparison == Comparison.Is && number == "0" ? Not(port.Value.Label) : port.Value.Label)}";
            return $"{name}: {Short(LabelOf(address, step))},{InWords(comparison)} {number}";
        }

        static string InWords(Comparison comparison)
        {
            switch (comparison)
            {
                case Comparison.AtLeast:
                    return " at least";
                case Comparison.AtMost:
                    return " at most";
                case Comparison.Above:
                    return " above";
                case Comparison.Below:
                    return " below";
                case Comparison.IsNot:
                    return " not";
                default:
                    return "";
            }
        }

        string Say(string address, ActionData action)
        {
            string name = NameOf(address, action.target);
            string number = action.from.Length > 0 ? action.from : Number(action.number);
            switch (action.kind)
            {
                case ActionKind.Do:
                    return $"{name} {LabelOf(address, action)}";
                case ActionKind.Set:
                    PortInfo? port = PortOf(address, action);
                    if (port.HasValue && port.Value.IsSwitch)
                        return $"{name} {(number == "0" ? Not(port.Value.Label) : port.Value.Label)}";
                    return $"{name}: {Short(LabelOf(address, action))} {number}";
                case ActionKind.Value:
                    return Changed(action, number);
                case ActionKind.Wait:
                    return "wait " + Seconds(action.seconds);
                case ActionKind.Move:
                    return $"{name} goes to {(action.to.Length > 0 || !IsOfExperience(address) ? NameOf(address, action.to) : "...")}";
                case ActionKind.Write:
                    return $"{name} says \"{action.text}\"";
                case ActionKind.Vibrate:
                    return "the hands feel it";
                case ActionKind.Edges:
                    return action.edges == ViewEdges.None ? "the edges of the view get clear" : $"the player sees {NameOf(action.edges)} at the edges{For(action.lasts)}";
                case ActionKind.Filter:
                    return action.filter == ViewFilter.None ? "the player sees as usual" : $"the player sees {NameOf(action.filter)}{For(action.lasts)}";
                case ActionKind.Finish:
                    return action.text.Length > 0 ? $"the game ends: \"{action.text}\"" : "the game ends";
                default:
                    return $"{name} {Verb(action.kind, action.target)}";
            }
        }

        // What a line says about its object as long as nothing is set.
        public string What(string address, RuleStep step) =>
            PortOf(address, step) is PortInfo port ? What(step, port) : step is ActionData action && action.kind > ActionKind.Set ? Verb(action.kind, action.target) : step.port;

        public static string What(RuleStep step, PortInfo port)
        {
            switch (step)
            {
                case TriggerData trigger when trigger.kind == TriggerKind.Event:
                case ActionData action when action.kind == ActionKind.Do:
                    return port.Label;
                case TriggerData trigger when trigger.kind == TriggerKind.Change:
                    return Short(port.Label) + " changes";
                case TriggerData trigger when !port.IsSwitch:
                    return Short(port.Label) + " gets to...";
            }
            if (!port.IsSwitch)
                return Short(port.Label) + "...";
            bool isOff = step is TriggerData when ? when.number == 0f : step is ConditionData condition ? condition.number == 0f : ((ActionData)step).number == 0f;
            return isOff ? Not(port.Label) : port.Label;
        }

        static string Changed(ActionData action, string number)
        {
            switch (action.change)
            {
                case ValueChange.SetTo:
                    return $"{action.value} = {number}";
                case ValueChange.CountUp:
                    return $"{action.value} counts up";
                case ValueChange.CountDown:
                    return $"{action.value} counts down";
                case ValueChange.Stop:
                    return $"{action.value} stops counting";
                default:
                    return action.from.Length == 0 && action.number < 0f ? $"{action.value} - {Number(-action.number)}" : $"{action.value} + {number}";
            }
        }

        // What every object can do, and the player.
        public static string Verb(ActionKind kind, string target = "")
        {
            bool isPlayer = target == RuleTargets.Player;
            switch (kind)
            {
                case ActionKind.Show:
                    return "appears";
                case ActionKind.Hide:
                case ActionKind.Remove:
                    return "disappears";
                case ActionKind.Move:
                    return "goes to...";
                case ActionKind.Push:
                    return "is pushed";
                case ActionKind.Paint:
                    return "changes colour";
                case ActionKind.PutBack:
                    return isPlayer ? "goes back to the start" : "goes back to its place";
                case ActionKind.Write:
                    return "says...";
                case ActionKind.Checkpoint:
                    return "comes back here from now on";
                case ActionKind.Vibrate:
                    return "feels it in the hands";
                case ActionKind.Edges:
                    return "sees something at the edges";
                case ActionKind.Filter:
                    return "sees through a filter";
                default:
                    return kind.ToString();
            }
        }

        static string For(float seconds) => seconds > 0f ? " for " + Seconds(seconds) : "";

        static string NameOf(ViewEdges edges)
        {
            switch (edges)
            {
                case ViewEdges.Dark:
                    return "darkness";
                case ViewEdges.Toxic:
                    return "poison";
                default:
                    return edges.ToString().ToLowerInvariant();
            }
        }

        static string NameOf(ViewFilter filter)
        {
            switch (filter)
            {
                case ViewFilter.NightVision:
                    return "with night vision";
                case ViewFilter.BlackAndWhite:
                    return "in black and white";
                case ViewFilter.HueShift:
                    return "in other colours";
                case ViewFilter.HueCycle:
                    return "in changing colours";
                case ViewFilter.Fisheye:
                    return "through a fisheye";
                case ViewFilter.XRay:
                    return "with X-ray";
                default:
                    return "in " + filter.ToString().ToLowerInvariant();
            }
        }

        // "is X" becomes "is not X".
        public static string Not(string label)
        {
            if (label.StartsWith("is ", StringComparison.Ordinal))
                return "is not " + label.Substring(3);
            if (label.StartsWith("has ", StringComparison.Ordinal))
                return "does not have " + label.Substring(4);
            return "not: " + label;
        }

        // Without what comes after a comma or a colon, which is there for whoever chooses it.
        public static string Short(string label)
        {
            int end = label.IndexOfAny(new[] { ',', ':' });
            return end < 0 ? label : label.Substring(0, end);
        }

        static string WithTags(string label, string[] tags)
        {
            if (tags == null)
                return label;
            string words = string.Join(" or ", tags);
            return label.Contains(Something) ? label.Replace(Something, words) : $"{label} by {words}";
        }

        // Of the rule, or else what the sensor itself is limited to. Null for anything.
        string[] TagsOf(string address, TriggerData trigger)
        {
            if (!(PortOf(address, trigger) is PortInfo port) || !port.Brings)
                return null;
            if (!IsAny(trigger.tags))
                return trigger.tags;
            string[] own = OwnTags(BehaviourOf(address, trigger, out string type), type);
            return IsAny(own) ? null : own;
        }

        static bool IsAny(string[] tags) => tags == null || tags.Length == 0 || TagFilter.Accepts(tags, TagFilter.AnyTag);

        // What the behaviour itself notices; null when it does not choose.
        internal static string[] OwnTags(BehaviourData data, string type)
        {
            if (data == null || !BehaviourCatalog.TryGet(type, out BehaviourDefinition definition))
                return null;
            FieldInfo tags = definition.SettingsType.GetField("tags");
            return tags != null && tags.FieldType == typeof(string[]) ? (string[])tags.GetValue(data.ReadSettings(definition)) : null;
        }

        // ---- Finding

        static bool IsOfExperience(string address) => address[0] == ':';

        // The path from the experience of what a rule calls this.
        public static string FullPath(string address, string target) => RuleEdits.FullPath(address.Substring(0, address.LastIndexOf(':')), target);

        public string NameOf(string address, string target)
        {
            if (target == RuleTargets.Trigger)
                return "what set it off";
            if (target == RuleTargets.Player)
                return "the player";
            RuleEdits.SplitPath(FullPath(address, target), out string id, out string part);
            if (_find(id) == null)
                return id.Length > 0 ? id : "nothing";
            return part.Length == 0 ? _nameOf(id) : $"{_nameOf(id)} / {NameOfPart(part)}";
        }

        public static string NameOfPart(string path) => path.Replace("/", " / ").Replace('-', ' ');

        BehaviourData BehaviourOf(string address, RuleStep step, out string type)
        {
            type = "";
            int dot = step.port.LastIndexOf('.');
            if (dot <= 0)
                return null;
            string key = step.port.Substring(0, dot);
            RuleEdits.SplitPath(FullPath(address, step.target), out string id, out string part);
            ObjectData node = _find(id)?.FindPart(part);
            if (node == null || !node.behaviours.TryGetValue(key, out BehaviourData data))
                return null;
            type = data.TypeFor(key);
            return data;
        }

        PortInfo? PortOf(string address, RuleStep step)
        {
            foreach (PortInfo state in ObjectState.All)
            {
                if (state.Name == step.port)
                    return state;
            }
            if (BehaviourOf(address, step, out string type) == null || !BehaviourCatalog.TryGet(type, out BehaviourDefinition definition))
                return null;
            string name = step.port.Substring(step.port.LastIndexOf('.') + 1);
            // Something it does and something that happens to it can have the same name.
            bool isInput = step is ActionData;
            foreach (PortInfo port in definition.Ports)
            {
                if (port.Name == name && port.IsInput == isInput)
                    return port;
            }
            return null;
        }

        // ---- Links, whose ends are written "wheel:mechanism.value"

        // "Lever: how far it is". isInput: the end that follows.
        public string Say(string address, string end, bool isInput)
        {
            RuleStep step = StepOf(end, isInput);
            return $"{NameOf(address, step.target)}: {Short(PortOf(address, step)?.LinkLabel ?? step.port)}";
        }

        public PortInfo? PortOf(string address, string end, bool isInput) => PortOf(address, StepOf(end, isInput));

        static RuleStep StepOf(string end, bool isInput)
        {
            int colon = end.IndexOf(':');
            RuleStep step = isInput ? new ActionData { kind = ActionKind.Set } : (RuleStep)new TriggerData { kind = TriggerKind.Value };
            step.target = colon < 0 ? "" : end.Substring(0, colon);
            step.port = end.Substring(colon + 1);
            return step;
        }

        string LabelOf(string address, RuleStep step) => PortOf(address, step)?.Label ?? step.port;

        // Whether there is something about it that only the port knows.
        public bool Brings(string address, RuleStep step) => PortOf(address, step) is PortInfo port && port.Brings;

        public bool IsSwitch(string address, RuleStep step) => PortOf(address, step) is PortInfo port && port.IsSwitch;

        static string Number(float number) => number.ToString("0.###", CultureInfo.InvariantCulture);

        static string Seconds(float seconds) => Number(seconds) + (seconds == 1f ? " second" : " seconds");
    }
}
