using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    [CatalogBehaviour("seat", typeof(SeatSettings), Description = "A place to sit.")]
    public class Seat : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider, ISeat
    {
        readonly EventPort _entered = new EventPort();
        readonly EventPort _left = new EventPort();
        readonly ValuePort _occupied = new ValuePort();

        SeatSettings _settings = new SeatSettings();

        public Transform Frame => this != null ? transform : null;
        public float EnterRadius => _settings.enterRadius;
        public float EyeHeight => _settings.eyeHeight;
        public Vector3 SlideLimit => _settings.slideLimit;
        public Vector3 ExitOffset => _settings.exitOffset;

        public void Configure(object settings) => _settings = (SeatSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Output("entered", _entered, "is sat on");
            ports.Output("left", _left, "is left");
            ports.Output("occupied", _occupied, "is taken", true);
        }

        public void SetOccupied(bool occupied)
        {
            _occupied.Set(occupied);
            (occupied ? _entered : _left).Raise(new EventSignal(gameObject, transform.position));
        }

        void OnEnable() => PlayerSeating.Register(this);

        void OnDisable() => PlayerSeating.Unregister(this);
    }
}
