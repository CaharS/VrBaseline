using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Behaviours.Sensors;
using VrBaseline.Core;

namespace VrBaseline.Experiences.Rules
{
    // Listens for one thing and sets its rule off.
    abstract class LiveTrigger
    {
        public Action<EventSignal> Fire;

        // What it is about has woken up.
        public virtual void Listen()
        {
        }

        // Everything shows how it is at the beginning.
        public virtual void Connect(float time)
        {
        }

        public virtual void Disconnect()
        {
        }

        public virtual void Tick(float time)
        {
        }
    }

    sealed class StartTrigger : LiveTrigger
    {
        public override void Connect(float time) => Fire(default);
    }

    sealed class EveryTrigger : LiveTrigger
    {
        readonly float _seconds;
        float _next;

        public EveryTrigger(float seconds) => _seconds = Mathf.Max(0.1f, seconds);

        public override void Connect(float time) => _next = time + _seconds;

        public override void Tick(float time)
        {
            if (time < _next)
                return;
            _next = Mathf.Max(_next + _seconds, time);
            Fire(default);
        }
    }

    sealed class EventTrigger : LiveTrigger
    {
        readonly EventPort _port;
        // Null for anything.
        readonly string[] _tags;

        public EventTrigger(EventPort port, string[] tags)
        {
            _port = port;
            _tags = Array.Exists(tags, tag => string.Equals(tag, TagFilter.AnyTag, StringComparison.OrdinalIgnoreCase)) ? null : tags;
        }

        public override void Listen() => _port.Raised += OnRaised;

        public override void Disconnect() => _port.Raised -= OnRaised;

        void OnRaised(EventSignal signal)
        {
            if (Accepts(signal.Source))
                Fire(signal);
        }

        bool Accepts(GameObject source)
        {
            if (_tags == null)
                return true;
            if (source == null)
                return false;
            if (RuleObjects.IsPlayer(source))
                return TagFilter.Accepts(_tags, Pressable.PlayerTag);
            var tags = source.GetComponentInParent<ObjectTags>();
            return TagFilter.Matches(_tags, tags);
        }
    }

    // A number of the game or of an object. Fires when the comparison becomes true and not while it stays true, or
    // without one every time it is another number.
    sealed class ValueTrigger : LiveTrigger
    {
        readonly GameValue _value;
        readonly ValuePort _port;
        readonly Comparison? _comparison;
        readonly float _number;
        bool _held;

        public ValueTrigger(GameValue value, ValuePort port, Comparison? comparison, float number)
        {
            _value = value;
            _port = port;
            _comparison = comparison;
            _number = number;
        }

        public override void Connect(float time)
        {
            _held = Holds(_value != null ? _value.Value : _port.Value);
            if (_value != null)
                _value.Changed += OnChanged;
            else
                _port.Changed += OnChanged;
        }

        public override void Disconnect()
        {
            if (_value != null)
                _value.Changed -= OnChanged;
            else
                _port.Changed -= OnChanged;
        }

        bool Holds(float value) => _comparison.HasValue && Compare.Holds(_comparison.Value, value, _number);

        void OnChanged(float value)
        {
            bool held = _held;
            _held = Holds(value);
            if (_held && !held || !_comparison.HasValue)
                Fire(default);
        }
    }
}
