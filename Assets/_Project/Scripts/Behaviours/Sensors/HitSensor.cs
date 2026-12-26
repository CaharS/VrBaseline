using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Sensors
{
    // Works on things that stand still as well: a wall notices the ball that hits it.
    [CatalogBehaviour("hit", typeof(HitSettings), Description = "Notices when something hits it hard enough, or an explosion reaches it.")]
    public class HitSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour, IBlastTarget
    {
        readonly EventPort _hit = new EventPort();
        readonly EventPort _blasted = new EventPort();
        readonly ValuePort _speed = new ValuePort();
        HitSettings _settings = new HitSettings();
        Transform _transform;
        float _readyTime;

        public void Configure(object settings) => _settings = (HitSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Output("hit", _hit, "is hit by something", true);
            ports.Output("blasted", _blasted, "is caught in an explosion", true);
            ports.Output("speed", _speed, "how fast the last hit was");
        }

        void Awake() => _transform = transform;

        // By now everything that brings a body has woken up.
        void Start()
        {
            var body = GetComponentInParent<Rigidbody>(true);
            if (body != null)
            {
                Listen(body.gameObject);
                return;
            }
            // Without a body each collider hears of its own collisions.
            foreach (Collider part in GetComponentsInChildren<Collider>(true))
            {
                if (!part.isTrigger)
                    Listen(part.gameObject);
            }
        }

        void Listen(GameObject target)
        {
            if (!target.TryGetComponent(out CollisionRelay relay))
                relay = target.AddComponent<CollisionRelay>();
            relay.Entered += OnHit;
        }

        void OnHit(Collision collision)
        {
            // The body may have other parts that this is not about.
            if (this == null || !isActiveAndEnabled || collision.contactCount == 0 || !collision.GetContact(0).thisCollider.transform.IsChildOf(_transform))
                return;
            float speed = collision.relativeVelocity.magnitude;
            if (speed < _settings.speed || Time.time < _readyTime)
                return;
            Rigidbody body = collision.rigidbody;
            GameObject other = body != null ? body.gameObject : collision.gameObject;
            if (!Matches(collision.collider, other))
                return;
            _readyTime = Time.time + _settings.cooldown;
            _speed.Set(speed);
            _hit.Raise(new EventSignal(other, collision.GetContact(0).point));
        }

        bool Matches(Collider collider, GameObject other)
        {
            if (collider.gameObject.layer == PlayerRig.Layer)
                return TagFilter.Accepts(_settings.tags, Pressable.PlayerTag);
            other.TryGetComponent(out ObjectTags tags);
            return TagFilter.Matches(_settings.tags, tags);
        }

        void IBlastTarget.OnBlast(EventSignal signal) => _blasted.Raise(signal);
    }
}
