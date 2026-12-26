using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Objects;
using Random = UnityEngine.Random;

namespace VrBaseline.Experiences.Rules
{
    // Finds everything a rule is about, once, so that running it is only calling what was found.
    sealed class RuleBuilder
    {
        readonly Func<string, ExperienceObject> _find;
        readonly IRulePlayer _player;

        // Paths are looked up by find. player may be null, then nothing happens to the player.
        public RuleBuilder(Func<string, ExperienceObject> find, IRulePlayer player)
        {
            _find = find;
            _player = player;
        }

        // Objects that rules move, hide or paint, so they cannot be drawn together with others. True when it only
        // ever happens to all of their parts at once.
        public static void CollectChanged(RuleData rule, Func<string, ExperienceObject> find, IDictionary<ExperienceObject, bool> changed)
        {
            if (!rule.enabled)
                return;
            foreach (ActionData action in rule.actions)
            {
                if (action.kind < ActionKind.Show || action.kind > ActionKind.PutBack || !IsPath(action.target) || find(action.target) is not ExperienceObject target)
                    continue;
                bool whole = action.kind != ActionKind.Paint;
                changed[target] = whole && (!changed.TryGetValue(target, out bool was) || was);
            }
        }

        // Throws an InvalidOperationException that says what is missing.
        public LiveRule Build(string address, GameObject owner, RuleData data)
        {
            var steps = new List<LiveRule.Step>();
            foreach (ActionData action in data.actions)
            {
                if (action.kind != ActionKind.Wait)
                    steps.Add(new LiveRule.Step { Do = ActionFor(action), Wait = -1f });
                // One of several never waits: nothing comes after it.
                else if (!data.random)
                    steps.Add(new LiveRule.Step { Wait = Mathf.Max(0f, action.seconds) });
            }
            return new LiveRule
            {
                Address = address,
                Owner = owner,
                HasOwner = owner != null,
                Triggers = Array.ConvertAll(data.when, TriggerFor),
                Conditions = Array.ConvertAll(data.conditions, ConditionFor),
                Any = data.any,
                Random = data.random,
                Steps = steps.ToArray(),
            };
        }

        LiveTrigger TriggerFor(TriggerData data)
        {
            switch (data.kind)
            {
                case TriggerKind.Start:
                    return new StartTrigger();
                case TriggerKind.Every:
                    return new EveryTrigger(data.seconds);
                case TriggerKind.Value:
                case TriggerKind.Change:
                    GameValue value = data.value.Length > 0 ? GameValues.Get(data.value) : null;
                    return new ValueTrigger(value, value == null ? FindPort(data, map => map.ValueOutputs) : null,
                        data.kind == TriggerKind.Change ? (Comparison?)null : data.comparison, data.number);
                default:
                    return new EventTrigger(FindPort(data, map => map.EventOutputs), data.tags);
            }
        }

        Func<bool> ConditionFor(ConditionData data)
        {
            if (data.kind == ConditionKind.Chance)
                return () => Random.value * 100f < data.chance;
            Func<float> value = ReaderFor(data);
            Comparison comparison = data.comparison;
            if (data.than.Length > 0)
            {
                GameValue than = GameValues.Get(data.than);
                return () => Compare.Holds(comparison, value(), than.Value);
            }
            float number = data.number;
            return () => Compare.Holds(comparison, value(), number);
        }

        Func<float> ReaderFor(RuleStep step)
        {
            if (step.value.Length > 0)
            {
                GameValue value = GameValues.Get(step.value);
                return () => value.Value;
            }
            if (ObjectState.Is(step.port))
            {
                ExperienceObject target = Find(step.target);
                return () => ObjectState.Read(step.port, target != null ? target.gameObject : null);
            }
            ValuePort port = FindPort(step, map => map.ValueOutputs);
            return () => port.Value;
        }

        Action<EventSignal> ActionFor(ActionData data)
        {
            switch (data.kind)
            {
                case ActionKind.Do:
                {
                    Component behaviour = FindBehaviour(data, out string port);
                    Action<EventSignal> handler = Get(PortMap.Of(behaviour).EventInputs, port, data);
                    return signal =>
                    {
                        if (behaviour != null)
                            handler(signal);
                    };
                }
                case ActionKind.Set:
                {
                    Component behaviour = FindBehaviour(data, out string port);
                    Action<float> handler = Get(PortMap.Of(behaviour).ValueInputs, port, data);
                    Func<float> number = NumberFor(data);
                    return _ =>
                    {
                        if (behaviour != null)
                            handler(number());
                    };
                }
                case ActionKind.Value:
                    return ChangeFor(data);
                case ActionKind.Vibrate:
                    return _ => _player?.Vibrate(data.strength, data.seconds);
                case ActionKind.Edges:
                    return _ => _player?.SetEdges(data.edges, data.strength, data.lasts);
                case ActionKind.Filter:
                    return _ => _player?.SetFilter(data.filter, data.strength, data.lasts);
                case ActionKind.Finish:
                    return _ => _player?.Finish(data.text);
                case ActionKind.Checkpoint:
                    return _ => _player?.Remember();
                default:
                    return ObjectActionFor(data);
            }
        }

        static Func<float> NumberFor(ActionData data)
        {
            if (data.from.Length == 0)
                return () => data.number;
            GameValue from = GameValues.Get(data.from);
            return () => from.Value;
        }

        static Action<EventSignal> ChangeFor(ActionData data)
        {
            GameValue value = GameValues.Get(data.value);
            Func<float> number = NumberFor(data);
            switch (data.change)
            {
                case ValueChange.SetTo:
                    return _ => value.Set(number());
                case ValueChange.CountUp:
                    return _ => value.PerSecond = Mathf.Abs(number());
                case ValueChange.CountDown:
                    return _ => value.PerSecond = -Mathf.Abs(number());
                case ValueChange.Stop:
                    return _ => value.PerSecond = 0f;
                default:
                    return _ => value.Set(value.Value + number());
            }
        }

        Action<EventSignal> ObjectActionFor(ActionData data)
        {
            ExperienceObject to = data.kind == ActionKind.Move ? Find(data.to) : null;
            if (data.target == RuleTargets.Player)
                return _ => ToPlayer(data, to);
            if (data.target != RuleTargets.Trigger)
            {
                ExperienceObject target = Find(data.target);
                return signal => ToObject(data, target, to, signal);
            }
            return signal =>
            {
                if (RuleObjects.IsPlayer(signal.Source))
                    ToPlayer(data, to);
                else
                    ToObject(data, RuleObjects.Whole(signal.Source), to, signal);
            };
        }

        void ToPlayer(ActionData data, ExperienceObject to)
        {
            if (data.kind == ActionKind.PutBack)
                _player?.PutBack();
            else if (data.kind == ActionKind.Move && to != null)
                _player?.Bring(RuleObjects.PlaceToStand(to), to.transform.forward);
        }

        static void ToObject(ActionData data, ExperienceObject target, ExperienceObject to, EventSignal signal)
        {
            if (target == null)
                return;
            switch (data.kind)
            {
                case ActionKind.Show:
                    RuleObjects.Show(target, true);
                    break;
                case ActionKind.Hide:
                    RuleObjects.Show(target, false);
                    break;
                case ActionKind.Remove:
                    RuleObjects.Remove(target);
                    break;
                case ActionKind.Move when to != null:
                    ObjectPlacing.Put(target.gameObject, to.transform.position, to.transform.rotation);
                    break;
                case ActionKind.Push:
                    RuleObjects.Push(target, data.direction, data.speed, signal.Position);
                    break;
                case ActionKind.Paint:
                    RuleObjects.Paint(target, data.color);
                    break;
                case ActionKind.PutBack:
                    RuleObjects.PutBack(target);
                    break;
                case ActionKind.Write:
                    if (target.GetComponentInChildren<TextLabel>(true) is TextLabel label)
                        label.Say(data.text);
                    break;
            }
        }

        // "" is the object that keeps the rule.
        static bool IsPath(string target) => target.Length == 0 || RuleTargets.IsObject(target);

        ExperienceObject Find(string path) =>
            (IsPath(path) ? _find(path) : null) ?? throw new InvalidOperationException(path.Length > 0 ? $"there is no '{path}'" : "it is not about any object");

        Component FindBehaviour(RuleStep step, out string port)
        {
            int dot = step.port.LastIndexOf('.');
            port = step.port.Substring(dot + 1);
            ExperienceObject target = Find(step.target);
            if (dot > 0 && target.Behaviours.TryGetValue(step.port.Substring(0, dot), out Component behaviour))
                return behaviour;
            throw new InvalidOperationException($"'{step.target}' has no '{step.port}'");
        }

        T FindPort<T>(RuleStep step, Func<PortMap, IReadOnlyDictionary<string, T>> list)
        {
            Component behaviour = FindBehaviour(step, out string port);
            return Get(list(PortMap.Of(behaviour)), port, step);
        }

        static T Get<T>(IReadOnlyDictionary<string, T> ports, string port, RuleStep step) =>
            ports.TryGetValue(port, out T found) ? found : throw new InvalidOperationException($"'{step.target}' has no '{step.port}'");
    }
}
