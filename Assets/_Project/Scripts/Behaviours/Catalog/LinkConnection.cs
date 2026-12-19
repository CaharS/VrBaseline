using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace VrBaseline.Behaviours.Catalog
{
    // One live link. Event to event and value to value pass through; a value reaching an event input
    // fires it when the value rises above one half.
    public sealed class LinkConnection
    {
        const float EventThreshold = 0.5f;

        readonly Component _from;
        readonly Component _to;
        readonly EventPort _eventOut;
        readonly ValuePort _valueOut;
        readonly Action<EventSignal> _eventIn;
        readonly Action<float> _valueIn;
        readonly float _scale;
        readonly float _offset;
        bool _connected;
        bool _above;

        LinkConnection(Component from, Component to, EventPort eventOut, ValuePort valueOut,
            Action<EventSignal> eventIn, Action<float> valueIn, float scale, float offset)
        {
            _from = from;
            _to = to;
            _eventOut = eventOut;
            _valueOut = valueOut;
            _eventIn = eventIn;
            _valueIn = valueIn;
            _scale = scale;
            _offset = offset;
        }

        // Returns null and an explanation when the ports do not exist or do not fit together.
        public static LinkConnection Create(Component from, string output, Component to, string input,
            float scale, float offset, out string error)
        {
            PortMap source = PortMap.Of(from);
            PortMap target = PortMap.Of(to);
            source.EventOutputs.TryGetValue(output, out EventPort eventOut);
            source.ValueOutputs.TryGetValue(output, out ValuePort valueOut);
            target.EventInputs.TryGetValue(input, out Action<EventSignal> eventIn);
            target.ValueInputs.TryGetValue(input, out Action<float> valueIn);

            error = null;
            if (eventOut == null && valueOut == null)
                error = $"{from.GetType().Name} has no output '{output}'";
            else if (eventIn == null && valueIn == null)
                error = $"{to.GetType().Name} has no input '{input}'";
            else if (eventOut != null && eventIn == null)
                error = $"event '{output}' cannot drive value input '{input}'";
            return error == null
                ? new LinkConnection(from, to, eventOut, valueOut, eventIn, valueIn, scale, offset)
                : null;
        }

        public void Connect()
        {
            if (_connected)
                return;
            _connected = true;
            if (_eventOut != null)
            {
                _eventOut.Raised += OnEvent;
                return;
            }

            _valueOut.Changed += OnValue;
            // The target starts with the current value; an event input must not fire for it.
            _above = Scaled(_valueOut.Value) > EventThreshold;
            if (_valueIn != null)
                OnValue(_valueOut.Value);
        }

        public void Disconnect()
        {
            if (!_connected)
                return;
            _connected = false;
            if (_eventOut != null)
                _eventOut.Raised -= OnEvent;
            else
                _valueOut.Changed -= OnValue;
        }

        float Scaled(float value) => value * _scale + _offset;

        void OnEvent(EventSignal signal)
        {
            if (IsAlive(_to))
                _eventIn(signal);
        }

        void OnValue(float raw)
        {
            if (!IsAlive(_to))
                return;

            float value = Scaled(raw);
            if (_valueIn != null)
            {
                _valueIn(value);
                return;
            }

            bool above = value > EventThreshold;
            if (above && !_above && IsAlive(_from))
                _eventIn(new EventSignal(_from.gameObject, _from.transform.position));
            _above = above;
        }

        static bool IsAlive(Object target) => target != null;
    }
}
