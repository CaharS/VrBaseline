using System;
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

        static int s_Layer = -1;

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
        [SerializeField] float _seatedHeightOffset = 0.5f;

        PlayerSettings _settings;
        CharacterController _body;
        LayerMask _bodyExcludeLayers;

        public static int Layer => s_Layer >= 0 ? s_Layer : s_Layer = UnityEngine.LayerMask.NameToLayer(LayerName);
        public static int LayerMask => 1 << Layer;

        public event Action SettingsApplied;

        public PlayerSettings Settings => _settings;
        public bool IsClimbing { get; private set; }
        public bool IsSeated { get; private set; }
        public bool IsFalling { get; private set; }
        // Lying in the dark after a hard landing.
        public bool IsDown { get; private set; }

        // Held up by the hands or a seat, so nothing may drop the player.
        public bool IsSupported => IsClimbing || IsSeated;

        internal void SetClimbing(bool climbing)
        {
            IsClimbing = climbing;
            ApplyLocomotion();
        }

        internal void SetSeated(bool seated)
        {
            IsSeated = seated;
            ApplyLocomotion();
            ApplyBody();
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

        // The body would be pushed around by the vehicle it sits in, and a fall passes everything on its way.
        // Decided in one place: a fall that ends in a seat must not leave the body hitting nothing for good.
        void ApplyBody()
        {
            if (_body != null)
                _body.excludeLayers = IsSeated || IsFalling ? ~0 : _bodyExcludeLayers;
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
            _move.moveSpeed = settings.moveSpeed;
            _move.enableFly = settings.fly;
            _gravity.useGravity = settings.gravity;

            _snapTurn.turnAmount = settings.snapTurnAngle;
            _smoothTurn.turnSpeed = settings.smoothTurnSpeed;

            for (int i = 0; i < _hands.Length; i++)
                _hands[i].SetMode(settings.handMode);
            for (int i = 0; i < _interactors.Length; i++)
            {
                _interactors[i].enabled = settings.grab;
                _interactors[i].enableFarCasting = settings.remoteGrab;
            }
            if (_head != null)
                _head.gameObject.SetActive(settings.physicalHead);

            float height = settings.stance == Stance.Seated ? _seatedHeightOffset : 0f;
            _stanceOffset.localPosition = new Vector3(0f, height, 0f);
            SettingsApplied?.Invoke();
        }

        // Sticks and teleport rest while the player is climbing, seated, falling or down; a seat also keeps its own direction.
        void ApplyLocomotion()
        {
            if (_settings == null)
                return;
            bool helpless = IsFalling || IsDown;
            _move.enabled = _settings.smoothMove && !IsSupported && !helpless;
            _teleport.SetAllowed(_settings.teleport && !IsSupported && !helpless);
            _snapTurn.enabled = _settings.turn == TurnMode.Snap && !IsSeated && !helpless;
            _smoothTurn.enabled = _settings.turn == TurnMode.Smooth && !IsSeated && !helpless;
        }
    }
}
