using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Trigger near a seat sits down, trigger with an empty hand stands up. While seated the rig rides along
    // with the seat; moving inside it (pulling on a handle) stays within the seat's limits.
    // Runs first, so hands and interactions of the frame already see the rig where the seat took it.
    [DefaultExecutionOrder(-300)]
    public class PlayerSeating : MonoBehaviour, IGravityController
    {
        const float FullVignetteSpeed = 4f;
        const float FullVignetteTurn = 60f;
        const float ExitProbeUp = 0.5f;
        const float ExitProbeDown = 1.5f;

        static readonly List<ISeat> s_Seats = new List<ISeat>();

        [SerializeField] PlayerRig _rig;
        [SerializeField] XROrigin _origin;
        [SerializeField] GravityProvider _gravity;
        [SerializeField] Respawner _respawner;
        [SerializeField] MotionVignette _vignette;
        [SerializeField] NearFarInteractor[] _hands;
        [Tooltip("Ray that works the settings panel; its trigger presses must not leave the seat.")]
        [SerializeField] XRRayInteractor _uiRay;

        Transform _originTransform;
        Transform _head;
        CharacterController _body;
        ISeat _seat;
        Vector3 _lastPosition;
        Quaternion _lastRotation;
        Vector3 _sitPosition;
        LayerMask _bodyExcludeLayers;

        public bool IsSeated => _seat != null;

        bool IGravityController.canProcess => isActiveAndEnabled;
        bool IGravityController.gravityPaused => false;

        public static void Register(ISeat seat) => s_Seats.Add(seat);

        public static void Unregister(ISeat seat) => s_Seats.Remove(seat);

        void Awake()
        {
            _originTransform = _origin.transform;
            _head = _origin.Camera.transform;
            _body = _origin.GetComponent<CharacterController>();
        }

        void OnEnable()
        {
            if (_respawner != null)
                _respawner.Respawned += OnRespawned;
        }

        void OnDisable()
        {
            if (_respawner != null)
                _respawner.Respawned -= OnRespawned;
            Leave();
        }

        void Update()
        {
            if (_seat != null && (_seat as Object == null || _seat.Frame == null || !_seat.Frame.gameObject.activeInHierarchy))
                Leave();
            if (_seat != null)
                FollowSeat();
            if (!TriggerPressed())
                return;
            if (_seat != null)
                Stand();
            else
            {
                ISeat nearest = FindSeat();
                if (nearest != null)
                    Sit(nearest);
            }
        }

        public void Sit(ISeat seat)
        {
            Leave();
            _seat = seat;
            Transform frame = seat.Frame;
            _origin.MatchOriginUpCameraForward(Vector3.up, frame.forward);
            _originTransform.position += frame.position + frame.up * seat.EyeHeight - _head.position;
            _sitPosition = frame.InverseTransformPoint(_originTransform.position);
            _lastPosition = frame.position;
            _lastRotation = frame.rotation;
            // The body would be pushed around by the vehicle it sits in.
            _bodyExcludeLayers = _body.excludeLayers;
            _body.excludeLayers = ~0;
            Physics.SyncTransforms();

            _gravity.TryLockGravity(this, GravityOverride.ForcedOff);
            _rig.SetSeated(true);
            seat.SetOccupied(true);
        }

        public void Stand()
        {
            if (_seat == null)
                return;
            Transform frame = _seat.Frame;
            Vector3 exit = frame.TransformPoint(_seat.ExitOffset);
            Leave();

            // Stand on whatever is there; with nothing below, gravity decides.
            float floor = exit.y;
            if (Physics.Raycast(exit + Vector3.up * ExitProbeUp, Vector3.down, out RaycastHit hit, ExitProbeUp + ExitProbeDown,
                    ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore))
                floor = hit.point.y;
            Vector3 head = _head.position;
            _originTransform.position += new Vector3(exit.x - head.x, floor - _originTransform.position.y, exit.z - head.z);
            Physics.SyncTransforms();
        }

        // Frees the player without moving them.
        void Leave()
        {
            if (_seat == null)
                return;
            ISeat seat = _seat;
            _seat = null;
            if (_body != null)
                _body.excludeLayers = _bodyExcludeLayers;
            if (_gravity != null)
            {
                _gravity.UnlockGravity(this);
                _gravity.ResetFallForce();
            }
            if (_vignette != null)
                _vignette.SetMotion(0f);
            _rig.SetSeated(false);
            if (seat as Object != null)
                seat.SetOccupied(false);
        }

        void OnRespawned() => Leave();

        void FollowSeat()
        {
            Transform frame = _seat.Frame;
            Vector3 position = frame.position;
            Quaternion rotation = frame.rotation;
            Quaternion turn = rotation * Quaternion.Inverse(_lastRotation);
            Vector3 moved = position - _lastPosition;
            _originTransform.SetPositionAndRotation(
                position + turn * (_originTransform.position - _lastPosition),
                turn * _originTransform.rotation);
            _lastPosition = position;
            _lastRotation = rotation;

            Vector3 limit = _seat.SlideLimit;
            Vector3 local = frame.InverseTransformPoint(_originTransform.position) - _sitPosition;
            var clamped = new Vector3(
                Mathf.Clamp(local.x, -limit.x, limit.x),
                Mathf.Clamp(local.y, -limit.y, limit.y),
                Mathf.Clamp(local.z, -limit.z, limit.z));
            if (clamped != local)
                _originTransform.position = frame.TransformPoint(_sitPosition + clamped);

            if (_vignette == null || Time.deltaTime <= 0f)
                return;
            float speed = moved.magnitude / Time.deltaTime / FullVignetteSpeed;
            float turning = Quaternion.Angle(Quaternion.identity, turn) / Time.deltaTime / FullVignetteTurn;
            _vignette.SetMotion(_rig.Settings.vehicleVignette ? Mathf.Max(speed, turning) : 0f);
        }

        bool TriggerPressed()
        {
            if (_uiRay != null && _uiRay.isActiveAndEnabled && _uiRay.TryGetCurrentUIRaycastResult(out _))
                return false;
            for (int i = 0; i < _hands.Length; i++)
            {
                if (!_hands[i].hasSelection && _hands[i].activateInput.ReadWasPerformedThisFrame())
                    return true;
            }
            return false;
        }

        ISeat FindSeat()
        {
            ISeat nearest = null;
            float best = float.MaxValue;
            Vector3 head = _head.position;
            for (int i = 0; i < s_Seats.Count; i++)
            {
                ISeat seat = s_Seats[i];
                Vector3 offset = head - seat.Frame.position;
                float height = offset.y;
                offset.y = 0f;
                float distance = offset.sqrMagnitude;
                if (distance > seat.EnterRadius * seat.EnterRadius || height < 0f || height > 2.5f || distance >= best)
                    continue;
                best = distance;
                nearest = seat;
            }
            return nearest;
        }

        bool IGravityController.TryLockGravity(GravityOverride gravityOverride) => _gravity.TryLockGravity(this, gravityOverride);
        void IGravityController.RemoveGravityLock() => _gravity.UnlockGravity(this);
        void IGravityController.OnGroundedChanged(bool isGrounded) { }
        void IGravityController.OnGravityLockChanged(GravityOverride gravityOverride) { }
    }
}
