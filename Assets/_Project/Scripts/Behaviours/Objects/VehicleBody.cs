using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // The player becomes this vehicle: looks from its eyes, at its size, and drives it. However it tips over, the eyes
    // stay level above it. Only a fixed camera leans into turns and speed, and a part named frame leans with it, or by
    // itself below a gimbal. Left alone, it lands and waits there for its remote control. Without one it goes back to
    // where it started, where the player can reach it.
    [CatalogBehaviour("vehicle-body", typeof(VehicleBodySettings), Description = "The trigger turns the player into it: they see with its eyes and drive it. A leaves it again.",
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
        const float LeanTime = 0.12f;
        const float GimbalTime = 0.2f;
        // How close to the ground it is down. It never quite touches it.
        const float Landed = 0.04f;
        // Slower towards the end, as a share of how fast it can sink.
        const float SlowestLanding = 0.4f;
        const float LandingTimePerMetre = 4f;
        // Speed tips it forwards less than going aside tips it over, or the way ahead would leave the picture.
        const float PitchShare = 0.4f;
        const float TurnShare = 0.8f;

        static readonly List<VehicleBody> s_All = new List<VehicleBody>();

        readonly EventPort _entered = new EventPort();
        readonly EventPort _left = new EventPort();
        readonly ValuePort _occupied = new ValuePort();

        VehicleBodySettings _settings = new VehicleBodySettings();
        Transform _transform;
        Transform _view;
        Transform _frame;
        Pose _frameRest;
        // Down and to the left, in degrees.
        Vector2 _lean;
        Vector2 _leansTo;
        IDrivable _drivable;
        Vector3 _startPosition;
        Quaternion _startRotation;
        // In the world: the view itself is turned along with the vehicle.
        Quaternion _looking = Quaternion.identity;
        // Seconds left to come down in; 0 when it is not landing.
        float _landing;
        float _landsAt;

        public static IReadOnlyList<VehicleBody> All => s_All;

        public Transform Whole => this != null ? transform : null;
        public Transform Frame => this != null ? _view : null;
        public float EnterRadius => RemoteControl.IsFor(this) ? 0f : _settings.enterRadius;
        public float EyeHeight => _settings.eyeHeight;
        public Vector3 SlideLimit => Vector3.Max(Vector3.zero, _settings.room * 0.5f - Vector3.one * (Margin * _settings.playerSize));
        public Vector3 ExitOffset => Vector3.zero;
        public float PlayerSize => _settings.playerSize;
        public bool FixesCamera => _settings.fixedCamera;
        public bool Flies => _drivable == null || _drivable.Flies;
        public BodyKind Kind => !Flies ? BodyKind.Car : _settings.gimbal ? BodyKind.CameraDrone : BodyKind.Drone;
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
            if (_frame != null)
                _frameRest = new Pose(_frame.localPosition, _frame.localRotation);
            _view = new GameObject("View").transform;
            _view.SetParent(_transform, false);
            _startPosition = _transform.position;
            _startRotation = _transform.rotation;
            if (!TryGetComponent(out _drivable))
                Debug.LogWarning("Vehicle body needs a vehicle or a car: " + name, this);
            PlaceView(1f);
        }

        void OnEnable()
        {
            s_All.Add(this);
            PlayerSeating.Register(this);
        }

        void OnDisable()
        {
            s_All.Remove(this);
            PlayerSeating.Unregister(this);
        }

        // An empty tag fits every vehicle.
        public bool HasTag(string tag) => string.IsNullOrEmpty(tag) || TryGetComponent(out ObjectTags tags) && tags.Has(tag);

        void Update() => Follow(Time.deltaTime);

        internal void Follow(float deltaTime)
        {
            _lean = Vector2.Lerp(_lean, _leansTo, 1f - Mathf.Exp(-deltaTime / LeanTime));
            if (_landing > 0f)
                Land(deltaTime);
            PlaceView(1f - Mathf.Exp(-deltaTime / GimbalTime));
        }

        // Leans around the eyes, so they stay where nothing is in their way.
        void PlaceView(float gimbalBlend)
        {
            Quaternion rotation = _transform.rotation;
            Quaternion ahead = PlayerSeating.Ahead((rotation * Vector3.up).y > Tumbling ? rotation : _view.rotation);
            Quaternion leaning = ahead * Quaternion.Euler(_lean.x, 0f, _lean.y);
            _looking = _settings.gimbal ? Quaternion.Slerp(_looking, ahead, gimbalBlend) : leaning;
            var eyes = new Vector3(0f, _settings.eyeHeight, 0f);
            Vector3 eyesAt = _transform.position + eyes;
            _view.SetPositionAndRotation(eyesAt - _looking * eyes, _looking);
            if (_frame != null)
                _frame.SetPositionAndRotation(eyesAt + leaning * (_frameRest.position - eyes), leaning * _frameRest.rotation);
        }

        public void SetOccupied(bool occupied)
        {
            _landing = 0f;
            Drive(default);
            if (!occupied)
            {
                if (!RemoteControl.IsFor(this))
                    Place(_startPosition, _startRotation);
                else if (Flies)
                    StartLanding();
            }
            // Its rotors turn until it is down.
            _occupied.Set(occupied || _landing > 0f);
            (occupied ? _entered : _left).Raise(new EventSignal(gameObject, _transform.position));
        }

        void StartLanding()
        {
            _landsAt = GroundBelow(_transform.position).y + Landed;
            float height = _transform.position.y - _landsAt;
            // Over nothing at all it stays in the air.
            if (height <= 0f)
                return;
            _landing = 2f + height * LandingTimePerMetre;
        }

        void Land(float deltaTime)
        {
            _landing -= deltaTime;
            float height = _transform.position.y - _landsAt;
            if (_landing > 0f && height > 0f)
            {
                Drive(new VehicleControls(Vector2.zero, new Vector2(0f, -Mathf.Clamp(height, SlowestLanding, 1f)), 0f, 0f));
                return;
            }
            _landing = 0f;
            Drive(default);
            _occupied.Set(false);
        }

        public void Drive(in VehicleControls controls)
        {
            if (_drivable != null)
                _drivable.Drive(controls);
            if (!_settings.fixedCamera)
                return;
            float aside = Mathf.Clamp(controls.Left.x + controls.Right.x * Mathf.Max(0f, controls.Left.y) * TurnShare, -1f, 1f);
            _leansTo = new Vector2(controls.Left.y * PitchShare, -aside) * _settings.lean;
        }

        public void PlaceAt(Vector3 eyes, Quaternion ahead)
        {
            Place(Flies ? eyes - Vector3.up * _settings.eyeHeight : GroundBelow(eyes), ahead);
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
            _lean = _leansTo = Vector2.zero;
            PlaceView(1f);
        }
    }
}
