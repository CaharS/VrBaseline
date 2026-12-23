using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // The player becomes this vehicle: looks from its eyes, at its size, and drives it with the sticks. However it
    // leans, the eyes stay level above it. A part named frame turns along with the player's own body, for vehicles that
    // have no front themselves. Left alone, it goes back to where it started.
    [CatalogBehaviour("vehicle-body", typeof(VehicleBodySettings), Description = "The trigger turns the player into it: they see with its eyes and drive it with the sticks.",
        Needs = new[] { "vehicle", "car" })]
    // Before the player's eyes follow it.
    [DefaultExecutionOrder(-310)]
    public class VehicleBody : MonoBehaviour, ICatalogBehaviour, IPortProvider, IVehicleBody
    {
        const string FrameName = "frame";
        // Between the eyes and the nearest wall for a player of full size, more than the camera cuts off.
        const float Margin = 0.12f;
        // Further over than this it is tumbling, and the view does not turn along.
        const float Tumbling = 0.3f;

        readonly EventPort _entered = new EventPort();
        readonly EventPort _left = new EventPort();
        readonly ValuePort _occupied = new ValuePort();

        VehicleBodySettings _settings = new VehicleBodySettings();
        Transform _transform;
        Transform _view;
        Transform _frame;
        IDrivable _drivable;
        Vector3 _startPosition;
        Quaternion _startRotation;

        public Transform Whole => this != null ? transform : null;
        public Transform Frame => this != null ? _view : null;
        public float EnterRadius => _settings.enterRadius;
        public float EyeHeight => _settings.eyeHeight;
        public Vector3 SlideLimit => Vector3.Max(Vector3.zero, _settings.room * 0.5f - Vector3.one * (Margin * _settings.playerSize));
        public Vector3 ExitOffset => Vector3.zero;
        public float PlayerSize => _settings.playerSize;
        public bool TurnsPlayer => !Flies;
        public bool Flies => _drivable == null || _drivable.Flies;
        public int Jumps => _drivable != null ? _drivable.Jumps : 0;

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
            _view = new GameObject("View").transform;
            _view.SetParent(_transform, false);
            _startPosition = _transform.position;
            _startRotation = _transform.rotation;
            if (!TryGetComponent(out _drivable))
                Debug.LogWarning("Vehicle body needs a vehicle or a car: " + name, this);
            Level();
        }

        void OnEnable() => PlayerSeating.Register(this);

        void OnDisable() => PlayerSeating.Unregister(this);

        void Update() => Level();

        void Level()
        {
            Quaternion rotation = _transform.rotation;
            _view.rotation = (rotation * Vector3.up).y > Tumbling ? PlayerSeating.Ahead(rotation) : PlayerSeating.Ahead(_view.rotation);
        }

        public void SetOccupied(bool occupied)
        {
            if (!occupied)
            {
                Drive(new VehicleControls(Vector2.zero, Vector2.zero, _startRotation, _startRotation));
                Place(_startPosition, _startRotation);
            }
            _occupied.Set(occupied);
            (occupied ? _entered : _left).Raise(new EventSignal(gameObject, _transform.position));
        }

        public void Drive(in VehicleControls controls)
        {
            if (_drivable != null)
                _drivable.Drive(controls);
            if (_frame != null)
                _frame.rotation = controls.Facing;
        }

        public void PlaceAt(Vector3 eyes, Quaternion ahead)
        {
            if (Flies)
                Place(eyes - _transform.up * _settings.eyeHeight, _startRotation);
            else
                Place(GroundBelow(eyes), ahead);
        }

        Vector3 GroundBelow(Vector3 eyes)
        {
            Vector3 ground = eyes;
            float best = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(eyes, Vector3.down, Mathf.Infinity, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= best || hit.collider.transform.IsChildOf(_transform))
                    continue;
                best = hit.distance;
                ground = hit.point;
            }
            return ground;
        }

        void Place(Vector3 position, Quaternion rotation)
        {
            if (_drivable != null)
                _drivable.Place(position, rotation);
            else
                _transform.SetPositionAndRotation(position, rotation);
            Level();
        }
    }
}
