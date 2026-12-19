using System;
using System.Collections.Generic;

namespace VrBaseline.Behaviours.Catalog
{
    // Named inputs and outputs of one behaviour.
    public sealed class PortMap
    {
        readonly Dictionary<string, EventPort> _eventOutputs = new Dictionary<string, EventPort>();
        readonly Dictionary<string, ValuePort> _valueOutputs = new Dictionary<string, ValuePort>();
        readonly Dictionary<string, Action<EventSignal>> _eventInputs = new Dictionary<string, Action<EventSignal>>();
        readonly Dictionary<string, Action<float>> _valueInputs = new Dictionary<string, Action<float>>();

        public IReadOnlyDictionary<string, EventPort> EventOutputs => _eventOutputs;
        public IReadOnlyDictionary<string, ValuePort> ValueOutputs => _valueOutputs;
        public IReadOnlyDictionary<string, Action<EventSignal>> EventInputs => _eventInputs;
        public IReadOnlyDictionary<string, Action<float>> ValueInputs => _valueInputs;

        public static PortMap Of(object behaviour)
        {
            var map = new PortMap();
            if (behaviour is IPortProvider provider)
                provider.CollectPorts(map);
            return map;
        }

        public void Output(string name, EventPort port) => _eventOutputs.Add(name, port);
        public void Output(string name, ValuePort port) => _valueOutputs.Add(name, port);
        public void Input(string name, Action<EventSignal> handler) => _eventInputs.Add(name, handler);
        public void Input(string name, Action<float> handler) => _valueInputs.Add(name, handler);
    }
}
