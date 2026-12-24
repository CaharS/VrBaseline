using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Sensors
{
    // Trigger volume: an object passing the filter raises the event. Cooldown keeps a bouncing ball to one hit.
    [CatalogBehaviour("area", typeof(AreaSettings), Description = "An invisible space that notices what comes into it.")]
    public class AreaSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        readonly TagFilter _filter = new TagFilter();
        readonly EventPort _entered = new EventPort();

        // Colliders of held objects inside the area, waiting to be let go.
        readonly List<Held> _held = new List<Held>();

        float _cooldown;
        float _readyTime;
        bool _ignoreHeld;

        struct Held
        {
            public Collider Collider;
            public Rigidbody Body;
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
            if (_ignoreHeld && IsHeld(holder))
                _held.Add(new Held { Collider = other, Body = holder });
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
                if (IsHeld(held.Body))
                    continue;
                _held.RemoveAt(i);
                // Gone or taken away from here by whoever noticed it first.
                if (held.Collider != null && held.Collider.enabled && held.Collider.gameObject.activeInHierarchy)
                    Enter(held.Collider);
            }
        }

        // In a hand or on the hook of a crane.
        static bool IsHeld(Rigidbody body) => body != null
            && (body.TryGetComponent(out XRBaseInteractable interactable) && interactable.isSelected || Winch.IsCarried(body));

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
            _entered.Raise(signal);
            Triggered?.Invoke(other);
        }
    }
}
