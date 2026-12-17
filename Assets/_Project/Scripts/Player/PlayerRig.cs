using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace VrBaseline.Player
{
    public class PlayerRig : MonoBehaviour
    {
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

        public PlayerSettings Settings => _settings;

        void Awake()
        {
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

            _move.enabled = settings.smoothMove;
            _move.moveSpeed = settings.moveSpeed;
            _move.enableFly = settings.fly;
            _gravity.useGravity = settings.gravity;

            _snapTurn.enabled = settings.turn == TurnMode.Snap;
            _snapTurn.turnAmount = settings.snapTurnAngle;
            _smoothTurn.enabled = settings.turn == TurnMode.Smooth;
            _smoothTurn.turnSpeed = settings.smoothTurnSpeed;

            _teleport.SetAllowed(settings.teleport);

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
        }
    }
}
