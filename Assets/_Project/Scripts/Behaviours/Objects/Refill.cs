using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Keeps the socket on the same object filled: a quiver, a rack of magazines, a ball dispenser. Above the
    // limit the oldest one that nobody holds disappears.
    [CatalogBehaviour("refill", typeof(RefillSettings), Description = "Puts a new object into its socket whenever that is empty.",
        Needs = new[] { "socket" })]
    public class Refill : MonoBehaviour, ICatalogBehaviour, INeedsSpawner
    {
        readonly List<XRBaseInteractable> _given = new List<XRBaseInteractable>();

        RefillSettings _settings = new RefillSettings();
        IObjectSpawner _spawner;
        Socket _socket;
        float _emptyTime;

        public void SetSpawner(IObjectSpawner spawner) => _spawner = spawner;

        public void Configure(object settings) => _settings = (RefillSettings)settings;

        void Start()
        {
            _socket = GetComponent<Socket>();
            if (_socket == null || _spawner == null)
            {
                Debug.LogWarning("Refill needs a socket on the same object: " + name, this);
                enabled = false;
                return;
            }
            // The first one is there from the start.
            _emptyTime = _settings.delay;
        }

        void Update()
        {
            if (_socket.hasSelection)
            {
                _emptyTime = 0f;
                return;
            }
            _emptyTime += Time.deltaTime;
            if (_emptyTime >= _settings.delay)
                Fill();
        }

        void Fill()
        {
            _emptyTime = 0f;
            GameObject created = _spawner.Spawn(_settings.template, transform.position, transform.rotation);
            if (created == null || !created.TryGetComponent(out XRBaseInteractable content))
            {
                Debug.LogWarning($"Refill cannot put '{_settings.template}' into a socket: {name}", this);
                if (created != null)
                    Destroy(created);
                enabled = false;
                return;
            }
            _socket.Insert(content);
            _given.Add(content);
            RemoveOldest();
        }

        void RemoveOldest()
        {
            _given.RemoveAll(content => content == null);
            for (int i = 0; i < _given.Count && _given.Count > _settings.maxAlive; i++)
            {
                if (_given[i].isSelected)
                    continue;
                Destroy(_given[i].gameObject);
                _given.RemoveAt(i--);
            }
        }
    }
}
