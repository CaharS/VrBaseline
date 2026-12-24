using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace VrBaseline.Player
{
    public class PlayerRig : MonoBehaviour
    {
        const string LayerName = "Player";
        const string RealThingsLayerName = "Real Things";
        const float FlySpeed = 4f;

        static int s_Layer = -1;
        static int s_RealThingsLayer = -1;

        [SerializeField] Transform _stanceOffset;
        [SerializeField] ContinuousMoveProvider _move;
        [SerializeField] SnapTurnProvider _snapTurn;
        [SerializeField] ContinuousTurnProvider _smoothTurn;
        [SerializeField] TeleportRayToggle _teleport;
        [SerializeField] GravityProvider _gravity;
        [SerializeField] PhysicsHand[] _hands;
        [Tooltip("Starts inactive; the physicalHead setting turns it on.")]
        [SerializeField] PhysicsHead _head;
        [SerializeField] NearFarInteractor[] _interactors;
        [SerializeField] PlayerBody _playerBody;
        [SerializeField] float _seatedHeightOffset = 0.5f;

        PlayerSettings _settings;
        CharacterController _body;
        LayerMask _bodyExcludeLayers;
        bool _leftStickTaken;
        bool _rightStickTaken;
        bool _holdsDouble;
        ISeat _seat;

        public static int Layer => s_Layer >= 0 ? s_Layer : s_Layer = UnityEngine.LayerMask.NameToLayer(LayerName);
        // Meets nothing by itself: only what is put down on one of them.
        public static int RealThingsLayer => s_RealThingsLayer >= 0 ? s_RealThingsLayer : s_RealThingsLayer = UnityEngine.LayerMask.NameToLayer(RealThingsLayerName);
        // All that belongs to the player and is no part of the world.
        public static int LayerMask => 1 << Layer | 1 << RealThingsLayer;

        public event Action SettingsApplied;
        // The player is about to leave their body behind for a vehicle; it is still where the rig is.
        public event Action LeavingBody;
        // True when they are back in that body.
        public event Action<bool> LeftVehicle;

        public PlayerSettings Settings => _settings;
        public PlayerBody Body => _playerBody;
        public bool LeftHandHolds { get; private set; }
        public bool RightHandHolds { get; private set; }
        public bool IsClimbing => LeftHandHolds || RightHandHolds;
        // Null when standing, and when the seat has disappeared.
        public ISeat Seat => _seat != null && _seat.Frame != null ? _seat : null;
        public bool IsSeated => Seat != null;
        // The player is the vehicle itself, without hands and legs.
        public bool IsVehicle { get; private set; }
        // Where the body stays behind that the player goes back to after being a vehicle. Null when there is none.
        public Pose? OwnPlace { get; private set; }
        // What that body goes on holding meanwhile.
        public List<Transform> StillHeld { get; } = new List<Transform>();
        public bool IsFalling { get; private set; }
        // How far what they stand on has taken them in this frame: turned around the origin of the world, then moved.
        public Pose Step { get; internal set; } = Pose.identity;
        // Lying in the dark after a hard landing.
        public bool IsDown { get; private set; }

        public TravelMode Travel { get; private set; }
        public bool IsEditing => Travel != TravelMode.Play;
        public bool IsAimingTeleport => _teleport.IsAiming;

        // Held up by the hands, a seat or nothing at all while editing, so nothing may drop the player.
        public bool IsSupported => IsClimbing || IsSeated || Floats;

        bool Floats => Travel == TravelMode.Fly || Travel == TravelMode.Miniature;

        // Which hands hold on to something that carries the player.
        internal void SetClimbing(bool left, bool right)
        {
            LeftHandHolds = left;
            RightHandHolds = right;
            ApplyLocomotion();
        }

        internal void ReportLeavingBody() => LeavingBody?.Invoke();

        internal void ReportLeftVehicle(bool backInBody) => LeftVehicle?.Invoke(backInBody);

        internal void SetSeat(ISeat seat, Pose? ownPlace = null)
        {
            _seat = seat;
            OwnPlace = ownPlace;
            bool isVehicle = seat is IVehicleBody;
            if (isVehicle != IsVehicle)
            {
                IsVehicle = isVehicle;
                Apply(_settings);
                return;
            }
            ApplyLocomotion();
            ApplyBody();
        }

        // Where a part of the rig is seen on the body that stayed behind: it does all that the player does.
        public Pose AtOwnPlace(Transform part)
        {
            Pose place = OwnPlace.Value;
            Transform rig = transform;
            return new Pose(place.position + place.rotation * rig.InverseTransformPoint(part.position),
                place.rotation * Quaternion.Inverse(rig.rotation) * part.rotation);
        }

        internal void SetFalling(bool falling)
        {
            IsFalling = falling;
            ApplyLocomotion();
            ApplyBody();
        }

        internal void SetDown(bool down)
        {
            IsDown = down;
            ApplyLocomotion();
        }

        // While editing the hands hold tools instead of objects.
        internal void SetTravel(TravelMode travel)
        {
            Travel = travel;
            _leftStickTaken = _rightStickTaken = false;
            if (_settings != null)
                Apply(_settings);
        }

        // A hand that moves something with its stick must not move the player with it.
        internal void SetTakenSticks(bool left, bool right)
        {
            if (left == _leftStickTaken && right == _rightStickTaken)
                return;
            _leftStickTaken = left;
            _rightStickTaken = right;
            ApplyLocomotion();
        }

        // A real thing in their hand cannot come along, so neither the experience nor the player may move away from it.
        internal void SetHoldsDouble(bool holds)
        {
            if (holds == _holdsDouble)
                return;
            _holdsDouble = holds;
            ApplyLocomotion();
        }

        // The body would be pushed around by the vehicle it sits in, and a fall passes everything on its way.
        // Decided in one place: a fall that ends in a seat must not leave the body hitting nothing for good.
        void ApplyBody()
        {
            if (_body != null)
                _body.excludeLayers = IsSeated || IsFalling || Floats ? ~0 : _bodyExcludeLayers;
        }

        void Awake()
        {
            _body = GetComponentInParent<CharacterController>();
            if (_body == null)
                _body = GetComponentInChildren<CharacterController>(true);
            if (_body != null)
                _bodyExcludeLayers = _body.excludeLayers;
            if (_settings == null)
                Apply(new PlayerSettings());
        }

        // The head body detaches to the scene root once active, so it is not destroyed with the rig.
        void OnDestroy()
        {
            if (_head != null)
                Destroy(_head.gameObject);
        }

        public void Apply(PlayerSettings settings)
        {
            _settings = settings;

            ApplyLocomotion();
            ApplyBody();
            bool flies = Travel == TravelMode.Fly;
            _move.moveSpeed = flies ? Mathf.Max(FlySpeed, settings.moveSpeed) : settings.moveSpeed;
            _move.enableFly = flies || settings.fly && !Floats;
            _gravity.useGravity = settings.gravity && !Floats;

            _snapTurn.turnAmount = settings.snapTurnAngle;
            _smoothTurn.turnSpeed = settings.smoothTurnSpeed;

            bool handless = IsEditing || IsVehicle;
            for (int i = 0; i < _hands.Length; i++)
                _hands[i].SetMode(handless ? HandMode.Ghost : settings.handMode);
            for (int i = 0; i < _interactors.Length; i++)
            {
                _interactors[i].enabled = settings.grab && !handless;
                _interactors[i].enableFarCasting = settings.remoteGrab;
            }
            if (_head != null)
                _head.gameObject.SetActive(settings.physicalHead && !handless);

            float height = settings.stance == Stance.Seated ? _seatedHeightOffset : 0f;
            _stanceOffset.localPosition = new Vector3(0f, height, 0f);
            SettingsApplied?.Invoke();
        }

        // Sticks and teleport rest while the player is climbing, seated, falling, down or holding on to something real that
        // is part of the experience; a seat also keeps its own direction.
        void ApplyLocomotion()
        {
            if (_settings == null)
                return;
            bool helpless = IsFalling || IsDown || _holdsDouble;
            bool turns = !IsSeated && !helpless && !_rightStickTaken;
            _move.enabled = (_settings.smoothMove || Floats) && !IsClimbing && !IsSeated && !helpless && !_leftStickTaken;
            _teleport.SetAllowed(_settings.teleport && !IsSupported && !helpless && !_rightStickTaken);
            _snapTurn.enabled = turns && (_settings.turn == TurnMode.Snap || Floats && _settings.turn == TurnMode.Off);
            _smoothTurn.enabled = turns && _settings.turn == TurnMode.Smooth;
        }
    }
}
