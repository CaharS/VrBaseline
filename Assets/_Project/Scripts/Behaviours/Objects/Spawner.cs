using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Creates an object from a template on every "spawn" event. Above the limit the oldest one disappears.
    [CatalogBehaviour("spawner", typeof(SpawnerSettings))]
    public class Spawner : MonoBehaviour, ICatalogBehaviour, INeedsSpawner, IPortProvider
    {
        // A bowstring that was barely touched shoots nothing.
        const float MinPower = 0.1f;

        readonly Queue<GameObject> _alive = new Queue<GameObject>();
        readonly EventPort _spawned = new EventPort();

        SpawnerSettings _settings = new SpawnerSettings();
        IObjectSpawner _spawner;
        Collider[] _ownColliders;
        float _power = 1f;
        float _readyTime;

        public void SetSpawner(IObjectSpawner spawner) => _spawner = spawner;

        public void Configure(object settings) => _settings = (SpawnerSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Input("spawn", Spawn);
            ports.Input("power", value => _power = Mathf.Clamp01(value));
            ports.Output("spawned", _spawned);
        }

        public void Spawn(EventSignal signal)
        {
            if (_spawner == null || Time.time < _readyTime || _settings.speed > 0f && _power < MinPower)
                return;
            GameObject created = _spawner.Spawn(_settings.template, transform.position, transform.rotation);
            if (created == null)
                return;

            _readyTime = Time.time + _settings.cooldown;
            while (_alive.Count >= _settings.maxAlive)
            {
                GameObject oldest = _alive.Dequeue();
                if (oldest != null)
                    Destroy(oldest);
            }
            _alive.Enqueue(created);

            if (_settings.speed > 0f && created.TryGetComponent(out Rigidbody body))
            {
                IgnoreOwnDevice(created);
                var device = GetComponentInParent<Rigidbody>();
                Vector3 carried = device != null ? device.linearVelocity : Vector3.zero;
                body.linearVelocity = carried + transform.forward * (_settings.speed * _power);
            }
            _spawned.Raise(new EventSignal(created, transform.position));
        }

        // A projectile starts inside the barrel and must not hit it.
        void IgnoreOwnDevice(GameObject created)
        {
            if (_ownColliders == null)
            {
                var device = GetComponentInParent<Rigidbody>();
                _ownColliders = device != null
                    ? device.GetComponentsInChildren<Collider>(true)
                    : GetComponentsInChildren<Collider>(true);
            }
            foreach (Collider projectile in created.GetComponentsInChildren<Collider>())
            {
                for (int i = 0; i < _ownColliders.Length; i++)
                {
                    if (_ownColliders[i] != null)
                        Physics.IgnoreCollision(projectile, _ownColliders[i]);
                }
            }
        }
    }
}
