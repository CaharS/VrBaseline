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
        readonly List<PortInfo> _all = new List<PortInfo>();

        // In the order the behaviour names them.
        public IReadOnlyList<PortInfo> All => _all;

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

        // The labels are for rule cards; see PortInfo.
        public void Output(string name, EventPort port, string label = null, bool brings = false)
        {
            _eventOutputs.Add(name, port);
            _all.Add(new PortInfo(name, label, false, true, brings));
        }

        public void Output(string name, ValuePort port, string label = null, bool isSwitch = false)
        {
            _valueOutputs.Add(name, port);
            _all.Add(new PortInfo(name, label, false, false, false, isSwitch));
        }

        public void Input(string name, Action<EventSignal> handler, string label = null)
        {
            _eventInputs.Add(name, handler);
            _all.Add(new PortInfo(name, label, true, true, false));
        }

        public void Input(string name, Action<float> handler, string label = null, bool isSwitch = false)
        {
            _valueInputs.Add(name, handler);
            _all.Add(new PortInfo(name, label, true, false, false, isSwitch));
        }
    }
}
