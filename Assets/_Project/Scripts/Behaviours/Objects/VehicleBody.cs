using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // The player becomes this vehicle: looks from its eyes, at its size, and drives it. However it tips over, the eyes
    // stay level above it. Only a fixed camera leans into turns and speed, and a part named frame leans with it, or by
    // itself above a gimbal. Left alone, it stays where it is, also in the air, and waits for its remote control. Without
    // one it goes back to where it started, where the player can reach it.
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
        // How close to the ground it stands on it. It never quite touches it.
        const float Landed = 0.05f;
        const float Pulled = 0.5f;
        // Speed tips it forwards less than going aside tips it over, or the way ahead would leave the picture.
        const float PitchShare = 0.4f;
        const float TurnShare = 0.8f;

        static readonly List<VehicleBody> s_All = new List<VehicleBody>();

        readonly EventPort _entered = new EventPort();
        readonly EventPort _left = new EventPort();
        readonly ValuePort _occupied = new ValuePort();
        readonly ValuePort _running = new ValuePort();
        readonly Gimbal _gimbal = new Gimbal();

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
            ports.Output("entered", _entered, "is entered");
            ports.Output("left", _left, "is left");
            ports.Output("occupied", _occupied, "is taken", true);
            // Also while it waits in the air.
            ports.Output("running", _running, "is running", true);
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
            LookAhead();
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
            Quaternion ahead = Ahead();
            _gimbal.Follow(ahead.eulerAngles.y, deltaTime);
            PlaceView(ahead);
        }

        void LookAhead()
        {
            Quaternion ahead = Ahead();
            _gimbal.Reset(ahead.eulerAngles.y);
            PlaceView(ahead);
        }

        Quaternion Ahead()
        {
            Quaternion rotation = _transform.rotation;
            return PlayerSeating.Ahead((rotation * Vector3.up).y > Tumbling ? rotation : _view.rotation);
        }

        // Leans around the eyes, so they stay where nothing is in their way.
        void PlaceView(Quaternion ahead)
        {
            Quaternion leaning = ahead * Quaternion.Euler(_lean.x, 0f, _lean.y);
            Quaternion looking = _settings.gimbal ? _gimbal.Rotation : leaning;
            var eyes = new Vector3(0f, _settings.eyeHeight, 0f);
            Vector3 eyesAt = _transform.position + eyes;
            _view.SetPositionAndRotation(eyesAt - looking * eyes, looking);
            if (_frame != null)
                _frame.SetPositionAndRotation(eyesAt + leaning * (_frameRest.position - eyes), leaning * _frameRest.rotation);
        }

        public void SetOccupied(bool occupied)
        {
            Drive(default);
            if (!occupied && !RemoteControl.IsFor(this))
                Place(_startPosition, _startRotation);
            else if (!occupied && Flies)
                // Stops at once, right there.
                Place(_transform.position, _transform.rotation);
            _occupied.Set(occupied);
            _running.Set(occupied || Flies && !IsDown());
            (occupied ? _entered : _left).Raise(new EventSignal(gameObject, _transform.position));
        }

        public void Drive(in VehicleControls controls)
        {
            Vector2 left = controls.Left;
            Vector2 right = controls.Right;
            // A car needs its triggers.
            if (_settings.gimbal && Flies && _gimbal.Take(right, controls.Gas > Pulled || controls.Brake > Pulled))
                right = Vector2.zero;
            if (_drivable != null)
                _drivable.Drive(new VehicleControls(left, right, controls.Gas, controls.Brake));
            if (!_settings.fixedCamera)
                return;
            float aside = Mathf.Clamp(left.x + right.x * Mathf.Max(0f, left.y) * TurnShare, -1f, 1f);
            _leansTo = new Vector2(left.y * PitchShare, -aside) * _settings.lean;
        }

        public void PlaceAt(Vector3 eyes, Quaternion ahead)
        {
            Vector3 place = eyes;
            if (Flies)
                place.y -= _settings.eyeHeight;
            else if (TryFindGround(eyes, Mathf.Infinity, out float ground))
                place.y = ground;
            Place(place, ahead);
        }

        bool IsDown() => TryFindGround(_transform.position + Vector3.up * _settings.eyeHeight, _settings.eyeHeight + Landed, out _);

        bool TryFindGround(Vector3 from, float distance, out float height)
        {
            height = float.MinValue;
            foreach (RaycastHit hit in Physics.RaycastAll(from, Vector3.down, distance, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.collider.transform.IsChildOf(_transform))
                    height = Mathf.Max(height, hit.point.y);
            }
            return height > float.MinValue;
        }

        void Place(Vector3 position, Quaternion rotation)
        {
            if (_drivable != null)
                _drivable.Place(position, rotation);
            else
                _transform.SetPositionAndRotation(position, rotation);
            _lean = _leansTo = Vector2.zero;
            LookAhead();
        }
    }
}
