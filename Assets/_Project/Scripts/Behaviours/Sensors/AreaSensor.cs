using System;
using UnityEngine;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Sensors
{
    // Trigger volume: an object passing the filter plays the effects. Cooldown keeps a bouncing ball to one hit.
    [RequireComponent(typeof(Collider))]
    public class AreaSensor : MonoBehaviour
    {
        [SerializeField] TagFilter _filter = new TagFilter();
        [SerializeField] float _cooldown = 1f;
        [SerializeField] Effect[] _effects = Array.Empty<Effect>();

        float _readyTime;

        public event Action<Collider> Triggered;

        public TagFilter Filter => _filter;

        void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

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
            Vector3 position = body != null ? body.position : other.bounds.center;
            for (int i = 0; i < _effects.Length; i++)
            {
                if (_effects[i] != null)
                    _effects[i].Play(position);
            }
            Triggered?.Invoke(other);
        }
    }
}
