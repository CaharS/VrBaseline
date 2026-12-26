using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Sensors
{
    // A guard or a camera: sees the player or tagged objects in front of it.
    [CatalogBehaviour("eyes", typeof(EyesSettings), Description = "Sees the player, or objects, in front of it like a guard or a camera.")]
    public class EyesSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        readonly EventPort _seen = new EventPort();
        readonly EventPort _lost = new EventPort();
        readonly ValuePort _seeing = new ValuePort();
        EyesSettings _settings = new EyesSettings();
        Transform _transform;
        Transform _head;
        bool _wantsPlayer;
        float _nextLook;
        float _since;
        Transform _found;
        bool _sees;

        public void Configure(object settings)
        {
            _settings = (EyesSettings)settings;
            _wantsPlayer = TagFilter.Accepts(_settings.tags, Pressable.PlayerTag);
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Output("seen", _seen, "sees something", true);
            ports.Output("lost", _lost, "loses sight of it", true);
            ports.Output("seeing", _seeing, "sees something", true);
        }

        void Awake()
        {
            _transform = transform;
            _nextLook = Sight.FirstLook();
        }

        void Start()
        {
            Camera head = Camera.main;
            if (head != null)
                _head = head.transform;
        }

        void OnDisable()
        {
            See(null);
            _found = null;
        }

        void Update()
        {
            if (Time.time < _nextLook)
                return;
            _nextLook += Sight.Interval;
            if (_nextLook < Time.time)
                _nextLook = Time.time + Sight.Interval;
            // Whom it already watches comes first, so it does not look from one to the other.
            Transform found = _found != null && _found.gameObject.activeInHierarchy && Sees(_found) ? _found : Find();
            if (found != null && _found == null)
                _since = Time.time;
            if (found == null || Time.time - _since >= _settings.seconds)
                See(found);
            _found = found;
        }

        Transform Find()
        {
            if (_wantsPlayer && _head != null && Sees(_head))
                return _head;
            IReadOnlyList<ObjectTags> all = ObjectTags.Active;
            for (int i = 0; i < all.Count; i++)
            {
                ObjectTags tags = all[i];
                if (TagFilter.Matches(_settings.tags, tags) && !tags.transform.IsChildOf(_transform) && !_transform.IsChildOf(tags.transform) && Sees(tags.transform))
                    return tags.transform;
            }
            return null;
        }

        bool Sees(Transform target)
        {
            Vector3 eye = _transform.position;
            Vector3 way = target.position - eye;
            return IsInView(way, _transform.forward, _settings.angle, _settings.range)
                && (_settings.throughWalls || Sight.IsClear(eye, target.position, _transform, target));
        }

        internal static bool IsInView(Vector3 way, Vector3 forward, float angle, float range) =>
            way.sqrMagnitude <= range * range && (angle >= 360f || Vector3.Angle(forward, way) <= angle * 0.5f);

        void See(Transform found)
        {
            bool sees = found != null;
            if (sees == _sees)
                return;
            _sees = sees;
            _seeing.Set(sees);
            Transform about = sees ? found : _found;
            (sees ? _seen : _lost).Raise(new EventSignal(about != null ? about.gameObject : null, about != null ? about.position : transform.position));
        }
    }
}
