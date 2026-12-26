using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Sensors
{
    // The head decides, the eyes are not tracked: whatever is in the middle of the view is looked at.
    [CatalogBehaviour("gaze", typeof(GazeSettings), Description = "Notices when the player looks at it.")]
    public class GazeSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        readonly EventPort _seen = new EventPort();
        readonly EventPort _lost = new EventPort();
        readonly ValuePort _looked = new ValuePort();
        GazeSettings _settings = new GazeSettings();
        Transform _transform;
        Transform _head;
        Renderer[] _renderers;
        float _nextLook;
        float _since;
        bool _aims;
        bool _sees;

        public void Configure(object settings) => _settings = (GazeSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Output("seen", _seen, "is looked at");
            ports.Output("lost", _lost, "is not looked at any more");
            ports.Output("looked", _looked, "is being looked at", true);
        }

        void Awake()
        {
            _transform = transform;
            _nextLook = Sight.FirstLook();
        }

        void Start()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            Camera head = Camera.main;
            if (head != null)
                _head = head.transform;
        }

        void OnDisable() => See(false);

        void Update()
        {
            if (Time.time < _nextLook || _head == null)
                return;
            _nextLook += Sight.Interval;
            if (_nextLook < Time.time)
                _nextLook = Time.time + Sight.Interval;
            bool aims = Aims();
            if (aims && !_aims)
                _since = Time.time;
            _aims = aims;
            See(aims && Time.time - _since >= _settings.seconds);
        }

        bool Aims()
        {
            var gaze = new Ray(_head.position, _head.forward);
            Bounds bounds = Measure();
            return bounds.SqrDistance(gaze.origin) <= _settings.range * _settings.range
                && Meets(gaze, bounds, _settings.slack, out Vector3 at)
                && Sight.IsClear(gaze.origin, at, null, _transform);
        }

        // Any part of it will do: people look at the head of a statue and not at its middle.
        internal static bool Meets(Ray gaze, Bounds bounds, float slack, out Vector3 at)
        {
            float distance = Mathf.Sqrt(bounds.SqrDistance(gaze.origin));
            at = bounds.ClosestPoint(gaze.GetPoint(Mathf.Max(0f, Vector3.Dot(bounds.center - gaze.origin, gaze.direction))));
            bounds.Expand(2f * distance * Mathf.Tan(slack * Mathf.Deg2Rad));
            return bounds.IntersectRay(gaze);
        }

        Bounds Measure()
        {
            var bounds = new Bounds(_transform.position, Vector3.zero);
            bool any = false;
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer part = _renderers[i];
                if (part == null)
                    continue;
                if (any)
                    bounds.Encapsulate(part.bounds);
                else
                    bounds = part.bounds;
                any = true;
            }
            return bounds;
        }

        void See(bool sees)
        {
            if (sees == _sees)
                return;
            _sees = sees;
            _looked.Set(sees);
            (sees ? _seen : _lost).Raise(new EventSignal(gameObject, transform.position));
        }
    }
}
