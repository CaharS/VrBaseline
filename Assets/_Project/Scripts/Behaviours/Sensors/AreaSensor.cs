using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Sensors
{
    // Trigger volume: something passing the filter comes in, is inside and leaves again. An object counts once,
    // however many colliders it has, and so does the player. Cooldown keeps a bouncing ball to one hit.
    [CatalogBehaviour("area", typeof(AreaSettings), Description = "An invisible space that notices what comes into it.")]
    public class AreaSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        // What is taken away or hidden inside never leaves by itself.
        const float LookInterval = 0.2f;

        readonly TagFilter _filter = new TagFilter();
        readonly EventPort _entered = new EventPort();
        readonly EventPort _left = new EventPort();
        readonly ValuePort _count = new ValuePort();
        readonly ValuePort _occupied = new ValuePort();
        // Colliders of held objects inside the area, waiting to be let go.
        readonly List<Held> _held = new List<Held>();
        readonly List<Inside> _inside = new List<Inside>();
        float _cooldown;
        float _readyTime;
        float _nextLook;
        bool _ignoreHeld;

        struct Held
        {
            public Collider Collider;
            public Rigidbody Body;
        }

        struct Inside
        {
            public Collider Collider;
            public GameObject Owner;
            public bool IsPlayer;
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

        public void CollectPorts(PortMap ports)
        {
            ports.Output("entered", _entered, "gets something in it", true);
            ports.Output("left", _left, "has something leave", true);
            ports.Output("count", _count, "how many are in it");
            ports.Output("occupied", _occupied, "has something in it", true);
        }

        internal void OnTriggerEnter(Collider other)
        {
            // The first part of a car may have hidden this area, and the other parts still arrive in the same step.
            if (!isActiveAndEnabled)
                return;
            // Those stand around the player and not in the experience.
            if (other.gameObject.layer == PlayerRig.RealThingsLayer)
                return;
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
            for (int i = _inside.Count - 1; i >= 0; i--)
            {
                if (_inside[i].Collider == other)
                    Leave(i);
            }
        }

        void OnDisable()
        {
            _held.Clear();
            _inside.Clear();
            Count();
        }

        void Update()
        {
            for (int i = _held.Count - 1; i >= 0; i--)
            {
                Held held = _held[i];
                if (IsHeld(held.Body))
                    continue;
                _held.RemoveAt(i);
                // Gone or taken away from here by whoever noticed it first.
                if (IsThere(held.Collider))
                    Enter(held.Collider);
            }
            if (_inside.Count == 0 || Time.time < _nextLook)
                return;
            _nextLook = Time.time + LookInterval;
            for (int i = _inside.Count - 1; i >= 0; i--)
            {
                if (i < _inside.Count && !IsThere(_inside[i].Collider))
                    Leave(i);
            }
        }

        static bool IsThere(Collider collider) => collider != null && collider.enabled && collider.gameObject.activeInHierarchy;

        // In a hand or on the hook of a crane.
        static bool IsHeld(Rigidbody body) => body != null
            && (body.TryGetComponent(out XRBaseInteractable interactable) && interactable.isSelected || Winch.IsCarried(body));

        void Enter(Collider other)
        {
            Rigidbody body = other.attachedRigidbody;
            GameObject owner = body != null ? body.gameObject : other.gameObject;
            bool isPlayer = other.gameObject.layer == PlayerRig.Layer;
            if (!Matches(owner, isPlayer))
                return;
            bool isNew = !IsInside(owner, isPlayer);
            _inside.Add(new Inside { Collider = other, Owner = owner, IsPlayer = isPlayer });
            if (!isNew)
                return;
            Count();
            if (Time.time < _readyTime)
                return;
            _readyTime = Time.time + _cooldown;
            _entered.Raise(new EventSignal(owner, body != null ? body.position : other.bounds.center));
            Triggered?.Invoke(other);
        }

        bool Matches(GameObject owner, bool isPlayer)
        {
            if (isPlayer)
                return TagFilter.Accepts(_filter.tags, Pressable.PlayerTag);
            owner.TryGetComponent(out ObjectTags tags);
            return _filter.Matches(tags);
        }

        void Leave(int index)
        {
            Inside gone = _inside[index];
            _inside.RemoveAt(index);
            if (IsInside(gone.Owner, gone.IsPlayer))
                return;
            Count();
            _left.Raise(new EventSignal(gone.Owner, gone.Owner != null ? gone.Owner.transform.position : transform.position));
        }

        bool IsInside(GameObject owner, bool isPlayer)
        {
            for (int i = 0; i < _inside.Count; i++)
            {
                if (isPlayer ? _inside[i].IsPlayer : _inside[i].Owner == owner)
                    return true;
            }
            return false;
        }

        void Count()
        {
            int count = 0;
            for (int i = 0; i < _inside.Count; i++)
            {
                bool isFirst = true;
                for (int j = 0; j < i && isFirst; j++)
                    isFirst = _inside[i].IsPlayer ? !_inside[j].IsPlayer : _inside[j].Owner != _inside[i].Owner;
                if (isFirst)
                    count++;
            }
            _count.Set(count);
            _occupied.Set(count > 0);
        }
    }
}
