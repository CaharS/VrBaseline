using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // The player becomes this vehicle: looks from its eyes, at its size, and flies it with the sticks. It flies to
    // where the player looks without turning itself; only a part named frame turns, along with the player's own body.
    // Left alone, it goes back to where it started.
    [CatalogBehaviour("vehicle-body", typeof(VehicleBodySettings), Description = "The trigger turns the player into it: they see with its eyes and fly it with the sticks.",
        Needs = new[] { "vehicle" })]
    public class VehicleBody : MonoBehaviour, ICatalogBehaviour, IPortProvider, IVehicleBody
    {
        const string FrameName = "frame";
        // Between the eyes and the nearest wall, more than the camera cuts off.
        const float Margin = 0.03f;

        readonly EventPort _entered = new EventPort();
        readonly EventPort _left = new EventPort();
        readonly ValuePort _occupied = new ValuePort();

        VehicleBodySettings _settings = new VehicleBodySettings();
        Transform _transform;
        Transform _frame;
        Vehicle _vehicle;
        Vector3 _startPosition;
        Quaternion _startRotation;

        public Transform Frame => this != null ? transform : null;
        public float EnterRadius => _settings.enterRadius;
        public float EyeHeight => _settings.eyeHeight;
        public Vector3 SlideLimit => Vector3.Max(Vector3.zero, _settings.room * 0.5f - Vector3.one * Margin);
        public Vector3 ExitOffset => Vector3.zero;
        public float PlayerSize => _settings.playerSize;

        public void Configure(object settings)
        {
            _settings = (VehicleBodySettings)settings;
            // Around the eyes, so the vehicle stops before they are in a wall.
            var room = gameObject.AddComponent<BoxCollider>();
            room.center = new Vector3(0f, _settings.eyeHeight, 0f);
            room.size = _settings.room;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Output("entered", _entered);
            ports.Output("left", _left);
            ports.Output("occupied", _occupied);
        }

        void Awake()
        {
            _transform = transform;
            _frame = _transform.Find(FrameName);
            _startPosition = _transform.position;
            _startRotation = _transform.rotation;
            if (!TryGetComponent(out _vehicle))
                Debug.LogWarning("Vehicle body needs a vehicle: " + name, this);
        }

        void OnEnable() => PlayerSeating.Register(this);

        void OnDisable() => PlayerSeating.Unregister(this);

        public void SetOccupied(bool occupied)
        {
            if (!occupied)
            {
                Steer(Vector3.zero, _startRotation);
                Place(_startPosition);
            }
            _occupied.Set(occupied);
            (occupied ? _entered : _left).Raise(new EventSignal(gameObject, _transform.position));
        }

        public void Steer(Vector3 way, Quaternion facing)
        {
            if (_vehicle != null)
                _vehicle.Steer(Quaternion.Inverse(_transform.rotation) * way);
            if (_frame != null)
                _frame.rotation = facing;
        }

        public void PlaceEyes(Vector3 eyes) => Place(eyes - _transform.up * _settings.eyeHeight);

        void Place(Vector3 position)
        {
            if (_vehicle != null)
                _vehicle.Place(position, _startRotation);
            else
                _transform.position = position;
        }
    }
}
