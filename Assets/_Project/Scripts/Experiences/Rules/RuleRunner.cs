using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences.Rules
{
    // Runs the rules of the experience while it is played. What one rule sets off comes after it and not in the
    // middle of it, and a chain that sets itself off again and again is stopped before it stops the game.
    public sealed class RuleRunner : MonoBehaviour
    {
        internal const int LongestChain = 32;
        internal const int MostPerFrame = 512;
        const float SweepInterval = 1f;
        const int FramesToSettle = 2;

        struct Fired
        {
            public LiveRule Rule;
            public EventSignal Signal;
            public int Depth;
        }

        struct Waiting
        {
            public LiveRule Rule;
            public EventSignal Signal;
            public int Next;
            public float Time;
        }

        readonly List<LiveRule> _rules = new List<LiveRule>();
        // Objects first have to wake up, and their links to pass on how things are.
        readonly List<LiveRule> _new = new List<LiveRule>();
        // Set off before the game began for the rules that start with it.
        readonly List<Fired> _early = new List<Fired>();
        readonly Queue<Fired> _fired = new Queue<Fired>();
        readonly List<Waiting> _waiting = new List<Waiting>();
        // How many of the new ones hear events already.
        int _listening;
        int _depth;
        int _thisFrame;
        bool _running;
        int _frames;
        float _nextSweep;
        float _now;

        // Address and problem. A rule that is stopped stays so until the game begins again.
        public event Action<string, string> Stopped;

        // Nothing happens any more.
        public bool IsOver { get; set; }

        internal int Count => _rules.Count + _new.Count;

        internal void Add(LiveRule rule)
        {
            foreach (LiveTrigger trigger in rule.Triggers)
                trigger.Fire = signal => Raise(rule, signal);
            rule.AddedFrame = Time.frameCount;
            _new.Add(rule);
        }

        // Something fast may hit its target in the first step after it was made.
        void FixedUpdate() => Listen(Time.frameCount);

        void Update() => Advance(Time.time, Time.deltaTime, Time.frameCount);

        void Listen(int frame)
        {
            for (; _listening < _new.Count && _new[_listening].AddedFrame < frame; _listening++)
            {
                foreach (LiveTrigger trigger in _new[_listening].Triggers)
                    trigger.Listen();
            }
        }

        internal void Advance(float time, float seconds, int frame)
        {
            _thisFrame = 0;
            _now = time;
            if (IsOver)
                return;
            Listen(frame);
            if (_frames < FramesToSettle)
            {
                if (++_frames < FramesToSettle)
                    return;
                ConnectNew();
                // The game has begun: now for what happened before.
                foreach (Fired early in _early)
                    Raise(early.Rule, early.Signal);
                _early.Clear();
            }
            else
            {
                GameValues.Tick(seconds);
                ConnectNew();
            }
            for (int i = 0; i < _rules.Count; i++)
            {
                LiveRule rule = _rules[i];
                if (rule.HasOwner && (rule.Owner == null || !rule.Owner.activeInHierarchy))
                    continue;
                for (int j = 0; j < rule.Triggers.Length; j++)
                    rule.Triggers[j].Tick(time);
            }
            GoOn(time);
            if (time >= _nextSweep)
            {
                _nextSweep = time + SweepInterval;
                Sweep();
            }
        }

        void ConnectNew()
        {
            int count = _listening;
            for (int i = 0; i < count; i++)
            {
                LiveRule rule = _new[i];
                _rules.Add(rule);
                foreach (LiveTrigger trigger in rule.Triggers)
                    trigger.Connect(_now);
            }
            _new.RemoveRange(0, count);
            _listening -= count;
        }

        // Rules that waited long enough go on where they were.
        void GoOn(float time)
        {
            for (int i = 0; i < _waiting.Count;)
            {
                Waiting next = _waiting[i];
                if (time < next.Time)
                {
                    i++;
                    continue;
                }
                _waiting.RemoveAt(i);
                if (next.Rule.IsGone || next.Rule.IsStopped)
                    continue;
                _running = true;
                Run(next.Rule, next.Next, next.Signal);
                _running = false;
                Process();
            }
        }

        // Of objects that are gone.
        void Sweep()
        {
            for (int i = _rules.Count - 1; i >= 0; i--)
            {
                if (!_rules[i].IsGone)
                    continue;
                foreach (LiveTrigger trigger in _rules[i].Triggers)
                    trigger.Disconnect();
                _rules.RemoveAt(i);
            }
        }

        void OnDestroy()
        {
            _rules.AddRange(_new);
            foreach (LiveRule rule in _rules)
            {
                foreach (LiveTrigger trigger in rule.Triggers)
                    trigger.Disconnect();
            }
        }

        void Raise(LiveRule rule, EventSignal signal)
        {
            if (IsOver || rule.IsStopped || rule.IsGone)
                return;
            var fired = new Fired { Rule = rule, Signal = signal, Depth = _depth + 1 };
            if (_frames < FramesToSettle)
            {
                _early.Add(fired);
                return;
            }
            _fired.Enqueue(fired);
            if (!_running)
                Process();
        }

        void Process()
        {
            _running = true;
            try
            {
                while (_fired.Count > 0)
                {
                    Fired next = _fired.Dequeue();
                    LiveRule rule = next.Rule;
                    if (IsOver || rule.IsStopped || rule.IsGone || !rule.ConditionsHold())
                        continue;
                    if (next.Depth > LongestChain || ++_thisFrame > MostPerFrame)
                    {
                        Stop(rule, "Stopped: it sets itself off again and again");
                        continue;
                    }
                    _depth = next.Depth;
                    if (rule.Random && rule.Steps.Length > 0)
                        Do(rule, rule.PickStep(), next.Signal);
                    else
                        Run(rule, 0, next.Signal);
                }
            }
            finally
            {
                _depth = 0;
                _running = false;
            }
        }

        void Run(LiveRule rule, int from, EventSignal signal)
        {
            for (int i = from; i < rule.Steps.Length && !IsOver; i++)
            {
                float wait = rule.Steps[i].Wait;
                if (wait >= 0f)
                {
                    _waiting.Add(new Waiting { Rule = rule, Signal = signal, Next = i + 1, Time = _now + wait });
                    return;
                }
                Do(rule, i, signal);
            }
        }

        // One step that goes wrong does not take the others with it.
        void Do(LiveRule rule, int step, EventSignal signal)
        {
            try
            {
                rule.Steps[step].Do?.Invoke(signal);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
                Stop(rule, "Stopped: " + exception.Message);
            }
        }

        void Stop(LiveRule rule, string problem)
        {
            if (rule.IsStopped)
                return;
            rule.IsStopped = true;
            Report(rule.Address, problem);
        }

        internal void Report(string address, string problem)
        {
            Debug.LogWarning($"Rule '{address}': {problem}", this);
            Stopped?.Invoke(address, problem);
        }
    }
}
