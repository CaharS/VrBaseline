using System;
using System.Collections.Generic;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Authoring
{
    // What a line of a rule can say about an object: everything its behaviours and those of its parts offer, what any
    // object can do, and what it could do with one more behaviour, which it then gets.
    public static class RuleOffers
    {
        public sealed class Offer
        {
            public string Label;
            public string Description = "";
            // Its target is a part of the object, "" for all of it.
            public RuleStep Step;
            // The behaviour it needs for that; null when it has it.
            public BehaviourDefinition Missing;
        }

        static readonly string[] s_Sensors = { "usable", "hit", "gaze", "eyes", "area", "pressable" };
        static readonly string[] s_Effects = { "confetti", "sound", "explosion", "light" };
        static readonly string[] s_Givers = { "pressable", "gaze", "area" };
        static readonly string[] s_Followers = { "light", "color", "visibility", "text" };

        // first: the part the player pointed at. What it does comes first.
        public static List<Offer> Triggers(ObjectData data, string first)
        {
            var offers = new List<Offer>();
            var numbers = new List<Offer>();
            foreach ((string part, ObjectData node) in Nodes(data, first))
            {
                var labels = new HashSet<string>();
                foreach ((string port, PortInfo info, BehaviourDefinition definition) in PortsOf(node))
                {
                    if (info.IsInput)
                        continue;
                    if (info.IsEvent)
                    {
                        labels.Add(info.Label);
                        offers.Add(New(info, definition, new TriggerData { target = part, port = port }));
                    }
                    else if (!info.IsSwitch)
                    {
                        numbers.Add(New(info, definition, new TriggerData { kind = TriggerKind.Value, target = part, port = port }));
                        numbers.Add(New(info, definition, new TriggerData { kind = TriggerKind.Change, target = part, port = port }));
                    }
                    // Often there is an event that says the same.
                    else if (!labels.Contains(info.Label))
                    {
                        offers.Add(New(info, definition, new TriggerData { kind = TriggerKind.Value, target = part, port = port, comparison = Comparison.Is, number = 1f }));
                        offers.Add(New(info, definition, new TriggerData { kind = TriggerKind.Value, target = part, port = port, comparison = Comparison.Is, number = 0f }));
                    }
                }
            }
            offers.AddRange(numbers);
            AddMissing(offers, data, s_Sensors, false, port => new TriggerData { port = port });
            return offers;
        }

        public static List<Offer> Conditions(ObjectData data, string first)
        {
            var offers = new List<Offer>();
            foreach ((string part, ObjectData node) in Nodes(data, first))
            {
                foreach ((string port, PortInfo info, BehaviourDefinition definition) in PortsOf(node))
                {
                    if (!info.IsInput && !info.IsEvent)
                        AddCondition(offers, part, port, info, definition);
                }
            }
            foreach (PortInfo state in ObjectState.All)
                AddCondition(offers, "", state.Name, state, null);
            return offers;
        }

        static void AddCondition(List<Offer> offers, string part, string port, PortInfo info, BehaviourDefinition definition)
        {
            if (!info.IsSwitch)
            {
                offers.Add(New(info, definition, new ConditionData { target = part, port = port }));
                return;
            }
            offers.Add(New(info, definition, new ConditionData { target = part, port = port, comparison = Comparison.Is, number = 1f }));
            offers.Add(New(info, definition, new ConditionData { target = part, port = port, comparison = Comparison.Is, number = 0f }));
        }

        public static List<Offer> Actions(ObjectData data, string first)
        {
            var offers = new List<Offer>();
            foreach ((string part, ObjectData node) in Nodes(data, first))
            {
                foreach ((string port, PortInfo info, BehaviourDefinition definition) in PortsOf(node))
                {
                    if (!info.IsInput)
                        continue;
                    if (info.IsEvent)
                    {
                        offers.Add(New(info, definition, new ActionData { target = part, port = port }));
                        continue;
                    }
                    offers.Add(New(info, definition, new ActionData { kind = ActionKind.Set, target = part, port = port, number = 1f }));
                    if (info.IsSwitch)
                        offers.Add(New(info, definition, new ActionData { kind = ActionKind.Set, target = part, port = port, number = 0f }));
                }
                if (Has(node, "text"))
                    offers.Add(new Offer { Label = WithPart(part, RuleText.Verb(ActionKind.Write)), Description = "Other words than before", Step = new ActionData { kind = ActionKind.Write, target = part } });
            }
            offers.AddRange(OfAny("", IsLoose(data)));
            AddMissing(offers, data, s_Effects, true, port => new ActionData { port = port });
            return offers;
        }

        // What can be done with something whatever it is. loose: it can be pushed.
        public static List<Offer> OfAny(string target, bool loose)
        {
            var offers = new List<Offer>();
            void Add(ActionKind kind, string description) =>
                offers.Add(new Offer { Label = RuleText.Verb(kind, target), Description = description, Step = new ActionData { kind = kind, target = target } });
            if (target == RuleTargets.Player)
            {
                Add(ActionKind.Move, "To an object: on top of something flat, in front of anything else");
                Add(ActionKind.PutBack, "To where the game starts, or the last place that was remembered");
                Add(ActionKind.Checkpoint, "Whoever falls from now on comes back to where they are at that moment");
                Add(ActionKind.Vibrate, "Both controllers buzz");
                Add(ActionKind.Edges, "Blood, darkness, poison or radiation creeps into the view");
                Add(ActionKind.Filter, "Night vision, X-ray, pixels, other colours");
                ((ActionData)offers[offers.Count - 1].Step).strength = 1f;
                return offers;
            }
            if (target == RuleTargets.Trigger)
            {
                Add(ActionKind.Remove, "For good, when it was made while playing");
            }
            else
            {
                Add(ActionKind.Show, "When it was hidden");
                Add(ActionKind.Hide, "Until something shows it again");
            }
            Add(ActionKind.Move, "To where another object is");
            Add(ActionKind.PutBack, "To where it was at the beginning, also when it was hidden");
            if (loose)
                Add(ActionKind.Push, "Up, forward, or away from what happened");
            Add(ActionKind.Paint, "All of it");
            return offers;
        }

        // For links: every number it has, or every one it can follow.
        public static List<Offer> Values(ObjectData data, string first, bool inputs)
        {
            var offers = new List<Offer>();
            RuleStep StepFor(string part, string port) => inputs ? new ActionData { kind = ActionKind.Set, target = part, port = port }
                : (RuleStep)new TriggerData { kind = TriggerKind.Value, target = part, port = port };
            foreach ((string part, ObjectData node) in Nodes(data, first))
            {
                foreach ((string port, PortInfo info, BehaviourDefinition definition) in PortsOf(node, true))
                {
                    if (info.IsInput == inputs && !info.IsEvent)
                        offers.Add(new Offer { Label = WithPart(part, info.LinkLabel), Description = definition.Description, Step = StepFor(part, port) });
                }
            }
            foreach (string id in inputs ? s_Followers : s_Givers)
            {
                if (Has(data, id) || !BehaviourCatalog.TryGet(id, out BehaviourDefinition definition) || ObjectBehaviours.MissingFor(definition, data) != null)
                    continue;
                foreach (PortInfo info in definition.Ports)
                {
                    if (info.LinkLabel != null && info.IsInput == inputs && !info.IsEvent)
                        offers.Add(new Offer { Label = info.LinkLabel, Description = GetsBehaviour(definition), Step = StepFor("", id + "." + info.Name), Missing = definition });
                }
            }
            return offers;
        }

        static string GetsBehaviour(BehaviourDefinition definition) => $"It gets the behaviour {definition.Name.ToLowerInvariant()} for this";

        static void AddMissing(List<Offer> offers, ObjectData data, string[] ids, bool inputs, Func<string, RuleStep> create)
        {
            foreach (string id in ids)
            {
                if (Has(data, id) || !BehaviourCatalog.TryGet(id, out BehaviourDefinition definition) || ObjectBehaviours.MissingFor(definition, data) != null)
                    continue;
                foreach (PortInfo info in definition.Ports)
                {
                    if (info.Label != null && info.IsInput == inputs && info.IsEvent)
                        offers.Add(new Offer
                        {
                            Label = info.Label,
                            Description = GetsBehaviour(definition),
                            Step = create(id + "." + info.Name),
                            Missing = definition,
                        });
                }
            }
        }

        static Offer New(PortInfo info, BehaviourDefinition definition, RuleStep step) => new Offer
        {
            Label = WithPart(step.target, RuleText.What(step, info)),
            Description = definition != null ? definition.Description : "",
            Step = step,
        };

        static string WithPart(string part, string label) => part.Length > 0 ? $"{RuleText.NameOfPart(part)} {label}" : label;

        static IEnumerable<(string Part, ObjectData Node)> Nodes(ObjectData data, string first)
        {
            ObjectData pointed = first.Length > 0 ? data.FindPart(first) : null;
            if (pointed != null)
                yield return (first, pointed);
            yield return ("", data);
            foreach (string part in WordList.Parts(data))
            {
                if (part != first && data.FindPart(part) is ObjectData node && node.enabled)
                    yield return (part, node);
            }
        }

        static IEnumerable<(string Port, PortInfo Info, BehaviourDefinition Definition)> PortsOf(ObjectData node, bool forLinks = false)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in node.behaviours)
            {
                if (!entry.Value.enabled || !BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition))
                    continue;
                foreach (PortInfo info in definition.Ports)
                {
                    if ((forLinks ? info.LinkLabel : info.Label) != null)
                        yield return (entry.Key + "." + info.Name, info, definition);
                }
            }
        }

        static bool Has(ObjectData node, string type)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in node.behaviours)
            {
                if (entry.Value.enabled && entry.Value.TypeFor(entry.Key) == type)
                    return true;
            }
            return false;
        }

        static bool IsLoose(ObjectData node)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in node.behaviours)
            {
                if (entry.Value.enabled && BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition) && definition.Motion == ObjectMotion.Free)
                    return true;
            }
            return false;
        }
    }
}
