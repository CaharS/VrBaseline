using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Objects
{
    [CatalogBehaviour("converter", typeof(ConverterSettings), Description = "Takes one thing and gives another, like a juicer or a charging station.")]
    public class Converter : MonoBehaviour, ICatalogBehaviour, INeedsSpawner, IPortProvider
    {
        readonly EventPort _done = new EventPort();
        readonly ValuePort _running = new ValuePort();

        ConverterSettings _settings = new ConverterSettings();
        IObjectSpawner _spawner;
        ResourceSupply _inputs;
        ResourceSupply _outputs;
        int _waiting;
        float _finishTime;

        public bool Running => _running.Value > 0f;

        bool GivesResource => !string.IsNullOrEmpty(_settings.outputKind);

        public void SetSpawner(IObjectSpawner spawner) => _spawner = spawner;

        public void Configure(object settings)
        {
            _settings = (ConverterSettings)settings;
            _inputs = null;
            _outputs = null;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("insert", Insert);
            ports.Input("start", (EventSignal signal) => _waiting++, "makes one");
            ports.Output("done", _done, "has made something", true);
            ports.Output("running", _running, "is at work", true);
        }

        public void Insert(EventSignal signal)
        {
            if (_settings.input != ConverterInput.Object || signal.Source == null)
                return;
            signal.Source.TryGetComponent(out ObjectTags tags);
            if (!TagFilter.Matches(_settings.inputTags, tags))
                return;
            // Already on its way in: another of its parts entered too.
            if (signal.Source.TryGetComponent(out ObjectIntake _))
                return;
            if (_settings.consumeInput && _settings.intake != ConverterIntake.Vanish)
            {
                ObjectIntake.Begin(signal.Source, transform, _settings.intakePosition, _settings.intakeTime,
                    _settings.intake == ConverterIntake.Shrink, () => _waiting++);
                return;
            }
            if (_settings.consumeInput)
            {
                // Hidden at once: Destroy waits for the end of the frame and the object could trigger again.
                signal.Source.SetActive(false);
                Destroy(signal.Source);
            }
            _waiting++;
        }

        void Update()
        {
            if (Running)
            {
                if (Time.time < _finishTime)
                    return;
                _running.Set(false);
                Produce();
            }
            // Started in the same frame, so a continuous converter never flickers for a visible frame.
            if (TryStart())
            {
                _finishTime = Time.time + _settings.duration;
                _running.Set(true);
            }
        }

        void OnDisable() => _running.Set(false);

        bool TryStart()
        {
            if (GivesResource && Outputs.FindRoom() == null)
                return false;

            switch (_settings.input)
            {
                case ConverterInput.Resource:
                    Resource resource = Inputs.FindAvailable(_settings.inputAmount);
                    return resource != null && resource.TryTake(_settings.inputAmount);
                case ConverterInput.None when GivesResource:
                    return true;
                default:
                    if (_waiting == 0)
                        return false;
                    _waiting--;
                    return true;
            }
        }

        void Produce()
        {
            Vector3 position = transform.TransformPoint(_settings.outputPosition);
            GameObject created = null;
            if (!string.IsNullOrEmpty(_settings.outputTemplate) && _spawner != null)
                created = _spawner.Spawn(_settings.outputTemplate, position, transform.rotation);
            if (GivesResource)
            {
                Resource target = Outputs.FindRoom();
                if (target != null)
                    target.Change(_settings.outputAmount);
            }
            _done.Raise(new EventSignal(created != null ? created : gameObject, position));
        }

        ResourceSupply Inputs => _inputs ??= new ResourceSupply(transform, _settings.inputPart, _settings.inputKind);
        ResourceSupply Outputs => _outputs ??= new ResourceSupply(transform, _settings.outputPart, _settings.outputKind);
    }
}
