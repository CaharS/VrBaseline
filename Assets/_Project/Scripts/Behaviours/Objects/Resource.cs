using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // An amount of something. On its own object (a battery) it is used through a socket; on a device it is built in.
    [CatalogBehaviour("resource", typeof(ResourceSettings), Description = "Holds an amount of something, like a battery or a magazine.")]
    public class Resource : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider
    {
        readonly ValuePort _amount = new ValuePort();
        readonly ValuePort _fraction = new ValuePort();
        readonly EventPort _emptied = new EventPort();
        readonly EventPort _filled = new EventPort();

        ResourceSettings _settings = new ResourceSettings();

        public string Kind => _settings.kind;
        public float Amount => _amount.Value;
        public float Available => Mathf.Max(0f, _amount.Value - _settings.min);
        public float Room => Mathf.Max(0f, _settings.max - _amount.Value);
        public float Fraction => _fraction.Value;
        public ResourceDisplay Display => _settings.display;

        public void Configure(object settings)
        {
            _settings = (ResourceSettings)settings;
            _settings.max = Mathf.Max(_settings.min, _settings.max);
            Store(_settings.amount);
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Output("amount", _amount, "what is in it");
            ports.Output("fraction", _fraction, "how full it is, 0 to 1");
            ports.Output("emptied", _emptied, "runs out");
            ports.Output("filled", _filled, "is full");
            ports.Input("refill", (EventSignal signal) => Change(Room), "is filled up");
            ports.Input("empty", (EventSignal signal) => Change(-Available), "is emptied");
        }

        public bool IsKind(string kind) => string.Equals(_settings.kind, kind, StringComparison.OrdinalIgnoreCase);

        // All or nothing.
        public bool TryTake(float amount)
        {
            if (Available + 1e-4f < amount)
                return false;
            Change(-amount);
            return true;
        }

        // Takes or adds as much as fits and returns how much the amount changed.
        public float Change(float delta)
        {
            float before = _amount.Value;
            Store(before + delta);
            float after = _amount.Value;
            if (after < before && after <= _settings.min)
                _emptied.Raise(new EventSignal(gameObject, transform.position));
            else if (after > before && after >= _settings.max)
                _filled.Raise(new EventSignal(gameObject, transform.position));
            return after - before;
        }

        void Awake()
        {
            if (_settings.display != ResourceDisplay.None)
                gameObject.AddComponent<ResourceGauge>();
        }

        void Update()
        {
            if (_settings.flowPerSecond != 0f)
                Change(_settings.flowPerSecond * Time.deltaTime);
        }

        void Store(float amount)
        {
            float value = Mathf.Clamp(amount, _settings.min, _settings.max);
            float span = _settings.max - _settings.min;
            _amount.Set(value);
            _fraction.Set(span > 0f ? (value - _settings.min) / span : 0f);
        }
    }
}
