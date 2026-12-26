using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Sensors
{
    // Wherever the object itself is: what is touched stands around the player and not in the experience.
    [CatalogBehaviour("real-thing", typeof(RealThingSettings), Description = "Notices when you touch or hold on to something that really stands in your room.")]
    public class RealThingSensor : MonoBehaviour, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        readonly EventPort _touched = new EventPort();
        readonly EventPort _held = new EventPort();
        readonly EventPort _released = new EventPort();
        readonly ValuePort _touching = new ValuePort();
        readonly ValuePort _holding = new ValuePort();

        RealThingSettings _settings = new RealThingSettings();
        bool _touches;
        bool _holds;
        // The last touch.
        Vector3 _where;

        public void Configure(object settings) => _settings = (RealThingSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Output("touched", _touched, "is touched in your room");
            ports.Output("held", _held, "is held in your room");
            ports.Output("released", _released, "is let go in your room");
            ports.Output("touching", _touching, "is touched in your room", true);
            ports.Output("holding", _holding, "is held in your room", true);
        }

        void Update()
        {
            RealTouch touch = RealTouch.Current;
            bool holds = false;
            Vector3 where = default;
            bool touches = touch != null && touch.Find(KindOf(_settings.what), out holds, out where);
            if (touches)
                _where = where;
            if (touches != _touches)
            {
                _touches = touches;
                _touching.Set(touches);
                (touches ? _touched : _released).Raise(new EventSignal(gameObject, _where));
            }
            if (holds == _holds)
                return;
            _holds = holds;
            _holding.Set(holds);
            if (holds)
                _held.Raise(new EventSignal(gameObject, _where));
        }

        internal static RealThingKind? KindOf(RealThingChoice what) =>
            what == RealThingChoice.Anything ? null : (RealThingKind)((int)what - 1);
    }
}
