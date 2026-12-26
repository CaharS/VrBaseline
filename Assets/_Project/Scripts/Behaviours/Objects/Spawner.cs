using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Creates an object from a template on every "spawn" event. Above the limit the oldest one disappears.
    // A "load" event already shows the next object and keeps it on the spawner until "spawn" lets it go.
    [CatalogBehaviour("spawner", typeof(SpawnerSettings), Description = "Creates new objects when it is told to.")]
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
        GameObject _loaded;
        Transform _loadedParent;
        RigidbodyInterpolation _loadedInterpolation;

        public void SetSpawner(IObjectSpawner spawner) => _spawner = spawner;

        public void Configure(object settings) => _settings = (SpawnerSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Input("spawn", Spawn, "makes one");
            ports.Input("load", Load);
            ports.Input("power", value => _power = Mathf.Clamp01(value), "its force, 0 to 1");
            ports.Output("spawned", _spawned, "makes something", true);
        }

        public void Spawn(EventSignal signal)
        {
            if (_spawner == null || Time.time < _readyTime || _settings.speed > 0f && _power < MinPower)
            {
                PutAway();
                return;
            }
            GameObject created = _loaded != null ? LetGo() : _spawner.Spawn(_settings.template, transform.position, transform.rotation);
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

        void Load(EventSignal signal)
        {
            if (_spawner == null || _loaded != null || Time.time < _readyTime)
                return;
            _loaded = _spawner.Spawn(_settings.template, transform.position, transform.rotation);
            if (_loaded == null)
                return;
            _loadedParent = _loaded.transform.parent;
            SetTouchable(_loaded, false);
            if (_loaded.TryGetComponent(out Rigidbody body))
            {
                // Interpolation would leave it behind the hand that moves the spawner.
                _loadedInterpolation = body.interpolation;
                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;
            }
            _loaded.transform.SetParent(transform, true);
        }

        GameObject LetGo()
        {
            GameObject loaded = _loaded;
            _loaded = null;
            loaded.transform.SetParent(_loadedParent, true);
            SetTouchable(loaded, true);
            if (loaded.TryGetComponent(out Rigidbody body))
            {
                body.position = loaded.transform.position;
                body.rotation = loaded.transform.rotation;
                body.interpolation = _loadedInterpolation;
                body.isKinematic = !ObjectRules.Simulate;
            }
            return loaded;
        }

        void PutAway()
        {
            if (_loaded != null)
                Destroy(_loaded);
            _loaded = null;
        }

        static void SetTouchable(GameObject target, bool touchable)
        {
            foreach (XRBaseInteractable interactable in target.GetComponentsInChildren<XRBaseInteractable>())
                interactable.enabled = touchable;
            foreach (Collider part in target.GetComponentsInChildren<Collider>())
            {
                if (!part.isTrigger)
                    part.enabled = touchable;
            }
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
