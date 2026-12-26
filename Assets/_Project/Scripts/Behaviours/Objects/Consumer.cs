using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // The condition of a device: "use" and "run" only pass on while there is enough resource, which they spend.
    [CatalogBehaviour("consumer", typeof(ConsumerSettings), Description = "Works only as long as there is enough of a resource, which it uses up.")]
    public class Consumer : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider
    {
        readonly EventPort _used = new EventPort();
        readonly EventPort _failed = new EventPort();
        readonly ValuePort _running = new ValuePort();

        ConsumerSettings _settings = new ConsumerSettings();
        ResourceSupply _supply;
        bool _run;

        public bool Running => _running.Value > 0f;

        public void Configure(object settings)
        {
            _settings = (ConsumerSettings)settings;
            _supply = null;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("use", Use, "uses some up");
            ports.Input("run", Run, "keeps using up", true);
            ports.Output("used", _used, "has used some up");
            ports.Output("failed", _failed, "has too little left");
            ports.Output("running", _running, "is running", true);
        }

        public void Use(EventSignal signal)
        {
            Resource resource = Supply.FindAvailable(_settings.perUse);
            bool paid = resource != null && resource.TryTake(_settings.perUse);
            (paid ? _used : _failed).Raise(signal);
        }

        void Run(float value)
        {
            bool run = value > 0.5f;
            if (run == _run)
                return;
            _run = run;
            Tick(0f);
            if (run && !Running)
                _failed.Raise(new EventSignal(gameObject, transform.position));
        }

        ResourceSupply Supply => _supply ??= new ResourceSupply(transform, _settings.source, _settings.kind);

        void Update()
        {
            if (_run)
                Tick(Time.deltaTime);
        }

        void OnDisable() => _running.Set(false);

        void Tick(float deltaTime)
        {
            Resource resource = _run ? Supply.FindAvailable(0f) : null;
            if (resource != null)
                resource.Change(-_settings.perSecond * deltaTime);
            _running.Set(resource != null);
        }
    }
}
