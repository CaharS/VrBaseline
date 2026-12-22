using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Sensors
{
    // Trigger volume: an object passing the filter plays the effects. Cooldown keeps a bouncing ball to one hit.
    [CatalogBehaviour("area", typeof(AreaSettings))]
    public class AreaSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        [SerializeField] TagFilter _filter = new TagFilter();
        [SerializeField] float _cooldown = 1f;
        [SerializeField] Effect[] _effects = Array.Empty<Effect>();

        readonly EventPort _entered = new EventPort();

        float _readyTime;

        public event Action<Collider> Triggered;

        public TagFilter Filter => _filter;

        void Reset()
        {
            if (TryGetComponent(out Collider area))
                area.isTrigger = true;
        }

        public void Configure(object settings)
        {
            var area = (AreaSettings)settings;
            _filter.tags = area.tags;
            _cooldown = area.cooldown;
            if (!TryGetComponent(out BoxCollider box))
                box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = area.size;
        }

        public void CollectPorts(PortMap ports) => ports.Output("entered", _entered);

        void OnTriggerEnter(Collider other)
        {
            if (Time.time < _readyTime)
                return;

            Rigidbody body = other.attachedRigidbody;
            GameObject owner = body != null ? body.gameObject : other.gameObject;
            owner.TryGetComponent(out ObjectTags tags);
            if (!_filter.Matches(tags))
                return;

            _readyTime = Time.time + _cooldown;
            var signal = new EventSignal(owner, body != null ? body.position : other.bounds.center);
            for (int i = 0; i < _effects.Length; i++)
            {
                if (_effects[i] != null)
                    _effects[i].Play(signal);
            }
            _entered.Raise(signal);
            Triggered?.Invoke(other);
        }
    }
}
