using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Sensors
{
    // Trigger volume: an object passing the filter plays the effects. Cooldown keeps a bouncing ball to one hit.
    [CatalogBehaviour("area", typeof(AreaSettings), Description = "An invisible space that notices what comes into it.")]
    public class AreaSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        [SerializeField] TagFilter _filter = new TagFilter();
        [SerializeField] float _cooldown = 1f;
        [SerializeField] Effect[] _effects = Array.Empty<Effect>();

        readonly EventPort _entered = new EventPort();

        // Colliders of held objects inside the area, waiting to be let go.
        readonly List<Held> _held = new List<Held>();

        float _readyTime;
        bool _ignoreHeld;

        struct Held
        {
            public Collider Collider;
            public XRBaseInteractable Interactable;
        }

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
            _ignoreHeld = area.ignoreHeld;
            if (!TryGetComponent(out BoxCollider box))
                box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = area.size;
        }

        public void CollectPorts(PortMap ports) => ports.Output("entered", _entered);

        void OnTriggerEnter(Collider other)
        {
            Rigidbody holder = other.attachedRigidbody;
            if (_ignoreHeld && holder != null && holder.TryGetComponent(out XRBaseInteractable held) && held.isSelected)
                _held.Add(new Held { Collider = other, Interactable = held });
            else
                Enter(other);
        }

        void OnTriggerExit(Collider other)
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                if (_held[i].Collider == other)
                    _held.RemoveAt(i);
            }
        }

        void OnDisable() => _held.Clear();

        void Update()
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                Held held = _held[i];
                if (held.Interactable != null && held.Interactable.isSelected)
                    continue;
                _held.RemoveAt(i);
                // Gone or taken away from here by whoever noticed it first.
                if (held.Collider != null && held.Collider.enabled && held.Collider.gameObject.activeInHierarchy)
                    Enter(held.Collider);
            }
        }

        void Enter(Collider other)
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
