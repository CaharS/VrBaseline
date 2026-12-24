using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Trigger near a seat sits down, trigger with an empty hand stands up. While seated the rig rides along
    // with the seat; moving inside it (pulling on a handle) stays within the seat's limits. Whoever sits in their real
    // seat meanwhile, once it is measured, has it exactly where the seat is. The seat first moves to where the table in
    // front of it fits the real one.
    // A vehicle body is entered the same way or with its remote control, but the player becomes it: at its size, looking
    // from its eyes, with sticks and triggers driving it. Their own body stays behind until A takes them back to it,
    // unless they have been the vehicle from the start.
    // Runs first, so hands and interactions of the frame already see the rig where the seat took it.
    [DefaultExecutionOrder(-300)]
    public class PlayerSeating : MonoBehaviour, IGravityController
    {
        const float FullVignetteSpeed = 4f;
        const float FullVignetteTurn = 60f;
        const float ExitProbeUp = 0.5f;
        const float ExitProbeDown = 1.5f;
        const float FadeOut = 0.1f;
        const float FadeIn = 0.15f;
        const float BlinkTime = 0.35f;
        const float StickDeadZone = 0.12f;
        const float TriggerDeadZone = 0.05f;
        const float SteepLook = 0.7f;
        // In the real seat for that long, somebody has sat down in it and does not only pass by.
        const float SettleTime = 0.5f;

        static readonly List<ISeat> s_Seats = new List<ISeat>();
        static readonly List<ITable> s_Tables = new List<ITable>();

        [SerializeField] PlayerRig _rig;
        [SerializeField] XROrigin _origin;
        [SerializeField] GravityProvider _gravity;
        [SerializeField] Respawner _respawner;
        [SerializeField] MotionVignette _vignette;
        [SerializeField] ScreenFader _fader;
        [SerializeField] NearFarInteractor[] _hands;
        [Tooltip("Trigger presses on a panel must not leave the seat.")]
        [SerializeField] PanelPointer _pointer;
        [SerializeField] RealFurniture _furniture;
        [FormerlySerializedAs("_flyAction")]
        [SerializeField] InputAction _leftStick = new InputAction("Fly", InputActionType.Value, "<XRController>{LeftHand}/{Primary2DAxis}");
        [FormerlySerializedAs("_riseAction")]
        [SerializeField] InputAction _rightStick = new InputAction("Rise", InputActionType.Value, "<XRController>{RightHand}/{Primary2DAxis}");
        [SerializeField] InputAction _leftTrigger = new InputAction("Brake", InputActionType.Value, "<XRController>{LeftHand}/{Trigger}");
        [SerializeField] InputAction _rightTrigger = new InputAction("Gas", InputActionType.Value, "<XRController>{RightHand}/{Trigger}");
        [SerializeField] InputAction _leaveAction = new InputAction("Leave Vehicle", InputActionType.Button, "<XRController>{RightHand}/{PrimaryButton}");

        Transform _originTransform;
        Camera _camera;
        ViewZoom _zoom;
        Transform _head;
        float _nearClip;
        ISeat _seat;
        // The seat as well, while the player is a vehicle.
        IVehicleBody _vehicle;
        Coroutine _change;
        Vector3 _lastPosition;
        Quaternion _lastRotation;
        Vector3 _sitPosition;
        Vector3 _exitOffset;
        // The seat is where the real one is.
        bool _inRealSeat;
        float _satDownFor;
        // How far the seat has moved for the table in front of it.
        Pose _seatMoved = Pose.identity;
        // From the way ahead of a vehicle to the rig.
        Quaternion _mount;
        // How the rig is turned before a wide lens makes the player look further.
        Quaternion _turn;
        WideLook _look;
        // False until the triggers have been let go once: the pull that got the player in is no gas.
        bool _triggersReady;
        int _jumps;

        public bool IsSeated => _seat != null;
        public IVehicleBody Vehicle => _vehicle;

        // A seat is in reach or taken, and the player could sit down in their real one for it.
        public bool IsNextToRealSeat { get; private set; }

        // The seat could not move far enough: the player's real table is not where the one in front of them is.
        public bool MissesRealTable { get; private set; }

        bool IGravityController.canProcess => isActiveAndEnabled;
        bool IGravityController.gravityPaused => false;

        public static void Register(ISeat seat) => s_Seats.Add(seat);

        public static void Unregister(ISeat seat) => s_Seats.Remove(seat);

        public static void Register(ITable table) => s_Tables.Add(table);

        public static void Unregister(ITable table) => s_Tables.Remove(table);

        void Awake()
        {
            _originTransform = _origin.transform;
            _camera = _origin.Camera;
            _camera.TryGetComponent(out _zoom);
            _nearClip = _camera.nearClipPlane;
            _head = _camera.transform;
        }

        void OnEnable()
        {
            if (_respawner != null)
                _respawner.Respawned += OnRespawned;
            _furniture.Changed += OnFurnitureChanged;
            _leaveAction.performed += OnLeavePressed;
            Application.onBeforeRender += HoldCamera;
        }

        void OnDisable()
        {
            if (_respawner != null)
                _respawner.Respawned -= OnRespawned;
            _furniture.Changed -= OnFurnitureChanged;
            _leaveAction.performed -= OnLeavePressed;
            Application.onBeforeRender -= HoldCamera;
            if (_change != null && _fader != null)
                _fader.FadeTo(0f, FadeIn);
            CancelChange();
            Leave(false);
        }

        void Update()
        {
            if (_seat != null && !Exists(_seat))
                Stand();
            if (_vehicle != null)
                BeVehicle();
            else if (_seat != null)
                FollowSeat();
            LookForRealSeat();
            if (_change != null || _vehicle != null || !TriggerPressed())
                return;
            if (_seat != null)
            {
                Stand();
                return;
            }
            ISeat nearest = FindSeat();
            if (nearest is IVehicleBody vehicle)
                _change = StartCoroutine(Change(vehicle));
            else if (nearest != null)
                Sit(nearest);
        }

        void OnLeavePressed(InputAction.CallbackContext context)
        {
            if (_change == null && _vehicle != null && _rig.OwnPlace.HasValue)
                _change = StartCoroutine(Change(null));
        }

        // From wherever the vehicle is.
        public void Steer(IVehicleBody vehicle)
        {
            if (_change == null && _vehicle == null && !_rig.IsClimbing && !_rig.IsFalling && !_rig.IsDown)
                _change = StartCoroutine(Change(vehicle));
        }

        void CancelChange()
        {
            if (_change != null)
                StopCoroutine(_change);
            _change = null;
        }

        static bool Exists(ISeat seat) => seat as Object != null && seat.Frame != null && seat.Frame.gameObject.activeInHierarchy;

        // Into a vehicle, or with null back into the player's own body.
        IEnumerator Change(IVehicleBody vehicle)
        {
            _fader.FadeTo(1f, FadeOut);
            yield return new WaitForSecondsRealtime(FadeOut);
            if (vehicle == null)
                Stand();
            else if (Exists(vehicle))
            {
                // The body that stays behind stands.
                Stand();
                _rig.ReportLeavingBody();
                BecomeFrom(vehicle, new Pose(_originTransform.position, _originTransform.rotation));
            }
            _fader.FadeTo(0f, FadeIn);
            _change = null;
        }

        // For good, with no body to go back to.
        public void Become(IVehicleBody vehicle) => BecomeFrom(vehicle, null);

        // Looks where the vehicle points.
        void BecomeFrom(IVehicleBody vehicle, Pose? ownPlace)
        {
            Leave(false);
            _vehicle = vehicle;
            _seat = vehicle;
            _originTransform.localScale = Vector3.one * vehicle.PlayerSize;
            // Something small gets much closer to things.
            _camera.nearClipPlane = _nearClip * vehicle.PlayerSize;
            Transform frame = vehicle.Frame;
            _origin.MatchOriginUpCameraForward(Vector3.up, frame.forward);
            _mount = Quaternion.Inverse(frame.rotation) * _originTransform.rotation;
            _lastPosition = frame.position;
            _lastRotation = frame.rotation;
            _turn = _originTransform.rotation;
            _look = default;
            _jumps = vehicle.Jumps;
            _originTransform.position += Eyes(vehicle) - _head.position;
            Physics.SyncTransforms();
            _triggersReady = false;
            EnableControls(true);
            Take(vehicle, ownPlace);
        }

        public void Sit(ISeat seat)
        {
            Leave(false);
            _seat = seat;
            _exitOffset = seat.ExitOffset;
            Settle();
            Take(seat, null);
        }

        // In their real seat the player may lean any way, because it is known where they are when sitting upright.
        // Otherwise their head is where it should be right now.
        void Settle()
        {
            PutSeatBack();
            Transform frame = _seat.Frame;
            _satDownFor = 0f;
            _inRealSeat = _furniture.HasPlayer;
            if (_inRealSeat)
                FitSeatToTable();
            _origin.MatchOriginUpCameraForward(Vector3.up, frame.forward);
            if (_inRealSeat)
                _originTransform.rotation = Ahead(frame.rotation) * Quaternion.Inverse(_furniture.SeatPose.rotation) * _originTransform.rotation;
            Vector3 eyes = _inRealSeat ? _furniture.SeatPose.position : _head.position;
            _originTransform.position += frame.position + frame.up * _seat.EyeHeight - eyes;
            _sitPosition = frame.InverseTransformPoint(_originTransform.position);
            _lastPosition = frame.position;
            _lastRotation = frame.rotation;
            Physics.SyncTransforms();
        }

        void FitSeatToTable()
        {
            Transform frame = _seat.Frame;
            Quaternion toSeat = Quaternion.Inverse(frame.rotation);
            ITable table = null;
            Pose edge = default;
            float nearest = Mathf.Infinity;
            for (int i = 0; i < s_Tables.Count; i++)
            {
                Pose inWorld = s_Tables[i].EdgeFor(Eyes(_seat));
                var seen = new Pose(frame.InverseTransformPoint(inWorld.position), toSeat * inWorld.rotation);
                float distance = TableFit.Distance(seen, _seat.EyeHeight);
                if (distance >= nearest)
                    continue;
                nearest = distance;
                edge = seen;
                table = s_Tables[i];
            }
            if (table == null || !TableFit.TryFind(edge, _seat.EyeHeight, table, _furniture.Room, out Pose moved, out bool fits))
                return;
            MoveSeat(moved);
            _seatMoved = moved;
            MissesRealTable = !fits;
        }

        void PutSeatBack()
        {
            Quaternion back = Quaternion.Inverse(_seatMoved.rotation);
            if (_seatMoved != Pose.identity && Exists(_seat))
                MoveSeat(new Pose(back * -_seatMoved.position, back));
            _seatMoved = Pose.identity;
            MissesRealTable = false;
        }

        // Seen from where it is now.
        void MoveSeat(Pose to)
        {
            Transform frame = _seat.Frame;
            frame.SetPositionAndRotation(frame.TransformPoint(to.position), frame.rotation * to.rotation);
        }

        void OnFurnitureChanged()
        {
            if (_seat != null && _vehicle == null && Exists(_seat))
                SettleAgain();
        }

        void SettleAgain()
        {
            Settle();
            _fader.FadeTo(1f, 0f);
            _fader.FadeTo(0f, BlinkTime);
        }

        // Sitting down with the trigger is possible anywhere in the room. The real seat may follow later.
        void LookForRealSeat()
        {
            IsNextToRealSeat = _furniture.HasSeat && _vehicle == null && !_rig.IsEditing && !_furniture.HasPlayer
                && (_seat != null ? !_inRealSeat : FindSeat() is ISeat seat && !(seat is IVehicleBody));
            if (_seat == null || _vehicle != null || _inRealSeat || !_furniture.HasPlayer)
            {
                _satDownFor = 0f;
                return;
            }
            _satDownFor += Time.unscaledDeltaTime;
            if (_satDownFor > SettleTime)
                SettleAgain();
        }

        void Take(ISeat seat, Pose? ownPlace)
        {
            _gravity.TryLockGravity(this, GravityOverride.ForcedOff);
            _rig.SetSeat(seat, ownPlace);
            seat.SetOccupied(true);
        }

        // Also when the seat has disappeared: sitting puts the rig below the floor, where it would fall forever.
        public void Stand()
        {
            if (_seat == null)
                return;
            if (_rig.OwnPlace.HasValue)
                Leave(true);
            else if (_vehicle != null)
                StandAt(_lastPosition, _vehicle.EyeHeight, Mathf.Infinity);
            else
                StandAt(Exists(_seat) ? _seat.Frame.TransformPoint(_seat.ExitOffset) : _lastPosition + _lastRotation * _exitOffset, ExitProbeUp, ExitProbeDown);
        }

        void StandAt(Vector3 exit, float probeUp, float probeDown)
        {
            Leave(false);

            // Stand on whatever is there; with nothing below, gravity decides.
            float floor = exit.y;
            if (Physics.Raycast(exit + Vector3.up * probeUp, Vector3.down, out RaycastHit hit, probeUp + probeDown,
                    ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore))
                floor = hit.point.y;
            Vector3 head = _head.position;
            _originTransform.position += new Vector3(exit.x - head.x, floor - _originTransform.position.y, exit.z - head.z);
            Physics.SyncTransforms();
        }

        // Frees the player, and leaves them where they are unless they go back to the body that stayed behind.
        void Leave(bool goesBack)
        {
            if (_seat == null)
                return;
            ISeat seat = _seat;
            bool wasVehicle = _vehicle != null;
            PutSeatBack();
            _seat = null;
            if (wasVehicle)
            {
                _vehicle = null;
                EnableControls(false);
                if (_camera != null)
                {
                    _camera.nearClipPlane = _nearClip;
                    _originTransform.localScale = Vector3.one;
                    if (goesBack)
                        _originTransform.SetPositionAndRotation(_rig.OwnPlace.Value.position, _rig.OwnPlace.Value.rotation);
                    else
                        // The camera may have been leaning.
                        _origin.MatchOriginUpCameraForward(Vector3.up, Ahead(_head.rotation) * Vector3.forward);
                    Physics.SyncTransforms();
                }
            }
            if (_gravity != null)
            {
                _gravity.UnlockGravity(this);
                _gravity.ResetFallForce();
            }
            if (_vignette != null)
                _vignette.SetMotion(0f);
            _rig.SetSeat(null);
            if (seat as Object != null)
                seat.SetOccupied(false);
            if (wasVehicle)
                _rig.ReportLeftVehicle(goesBack);
        }

        void EnableControls(bool on)
        {
            foreach (InputAction control in new[] { _leftStick, _rightStick, _leftTrigger, _rightTrigger, _leaveAction })
            {
                if (on)
                    control.Enable();
                else
                    control.Disable();
            }
        }

        // The respawner brings back the light as well.
        void OnRespawned()
        {
            CancelChange();
            Leave(false);
        }

        void BeVehicle()
        {
            Transform frame = _vehicle.Frame;
            Vector3 position = frame.position;
            Quaternion rotation = frame.rotation;
            bool jumped = _vehicle.Jumps != _jumps;
            Vector3 moved = position - _lastPosition;
            if (_vehicle.FixesCamera)
                _turn = rotation * _mount;
            else
                RideInside(frame, moved, Mathf.DeltaAngle(_lastRotation.eulerAngles.y, rotation.eulerAngles.y), jumped);
            HoldCamera();
            _lastPosition = position;
            _lastRotation = rotation;

            _vehicle.Drive(ReadControls());
            // Only its speed darkens the edges. Whoever is the vehicle turns it themselves and wants to see where to.
            if (jumped)
                Blink();
            else
                ShowMotion(moved, 0f);
        }

        // Its movement carries the rig, and so does its turning, unless players turn only by themselves here. The head moves
        // freely within the vehicle and takes the rig's place along beyond that, so it never looks into a wall.
        void RideInside(Transform frame, Vector3 moved, float turned, bool jumped)
        {
            TurnAroundHead(_turn, _head.position);
            _originTransform.position += moved;
            // Steps, as when walking, would be a jolt every moment: a vehicle turns nearly all the time.
            if (jumped || _rig.Settings.turn != TurnMode.Off)
                _originTransform.RotateAround(frame.position, Vector3.up, turned);
            _turn = _originTransform.rotation;

            Vector3 aside = frame.InverseTransformPoint(_head.position) - new Vector3(0f, _vehicle.EyeHeight, 0f);
            Vector3 kept = Within(aside, _vehicle.SlideLimit);
            if (kept != aside)
                _originTransform.position += frame.TransformVector(kept - aside);
        }

        // However the head moves, a fixed camera stays on its vehicle. In any vehicle a wide lens makes the player look
        // further than they turn their head. It gets its latest pose just before the picture is drawn.
        [BeforeRenderOrder(500)]
        void HoldCamera()
        {
            if (_vehicle == null || !Exists(_vehicle))
                return;
            Vector3 eyes = _vehicle.FixesCamera ? Eyes(_vehicle) : _head.position;
            Quaternion head = _mount * Quaternion.Inverse(_originTransform.rotation) * _head.rotation;
            Quaternion further = _look.Further(head, _zoom != null ? _zoom.Zoom : 1f);
            TurnAroundHead(_turn * Quaternion.Inverse(_mount) * further * _mount, eyes);
        }

        // Turns the rig and moves it to where the head is at the given place.
        void TurnAroundHead(Quaternion rotation, Vector3 head)
        {
            _originTransform.rotation = rotation;
            _originTransform.position += head - _head.position;
        }

        VehicleControls ReadControls()
        {
            Vector2 right = _rightStick.ReadValue<Vector2>();
            float gas = PastDeadZone(_rightTrigger.ReadValue<float>());
            float brake = PastDeadZone(_leftTrigger.ReadValue<float>());
            // On a panel they press buttons.
            _triggersReady = (_triggersReady || gas == 0f && brake == 0f) && !_pointer.IsInUse;
            return new VehicleControls(PastDeadZone(_leftStick.ReadValue<Vector2>()),
                new Vector2(PastDeadZone(new Vector2(right.x, 0f)).x, PastDeadZone(new Vector2(0f, right.y)).y),
                _triggersReady ? gas : 0f, _triggersReady ? brake : 0f);
        }

        // It is somewhere else all of a sudden.
        void Blink()
        {
            _jumps = _vehicle.Jumps;
            if (_change != null)
                return;
            _fader.FadeTo(1f, 0f);
            _fader.FadeTo(0f, BlinkTime);
        }

        static Vector3 Eyes(ISeat seat) => seat.Frame.TransformPoint(0f, seat.EyeHeight, 0f);

        static Vector3 Within(Vector3 local, Vector3 limit) => new Vector3(
            Mathf.Clamp(local.x, -limit.x, limit.x),
            Mathf.Clamp(local.y, -limit.y, limit.y),
            Mathf.Clamp(local.z, -limit.z, limit.z));

        // Where the player looks, without up and down. Looking steeply up or down, the top of the head says it better.
        internal static Quaternion Ahead(Quaternion head)
        {
            Vector3 look = head * Vector3.forward;
            Vector3 ahead = look.y < -SteepLook ? head * Vector3.up : look.y > SteepLook ? head * Vector3.down : look;
            ahead.y = 0f;
            return ahead.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(ahead) : Quaternion.identity;
        }

        // Starts from 0 past the dead zone, in the same direction, and never beyond 1.
        internal static Vector2 PastDeadZone(Vector2 stick)
        {
            float tilt = stick.magnitude;
            return tilt <= StickDeadZone ? Vector2.zero : stick / tilt * Mathf.InverseLerp(StickDeadZone, 1f, tilt);
        }

        static float PastDeadZone(float trigger) => Mathf.InverseLerp(TriggerDeadZone, 1f, trigger);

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

            Vector3 local = frame.InverseTransformPoint(_originTransform.position) - _sitPosition;
            Vector3 clamped = Within(local, _seat.SlideLimit);
            if (clamped != local)
                _originTransform.position = frame.TransformPoint(_sitPosition + clamped);
            ShowMotion(moved, Quaternion.Angle(Quaternion.identity, turn));
        }

        void ShowMotion(Vector3 moved, float turned)
        {
            if (_vignette == null || Time.deltaTime <= 0f)
                return;
            float speed = moved.magnitude / Time.deltaTime / FullVignetteSpeed;
            float turning = turned / Time.deltaTime / FullVignetteTurn;
            _vignette.SetMotion(_rig.Settings.vehicleVignette ? Mathf.Max(speed, turning) : 0f);
        }

        bool TriggerPressed()
        {
            if (_pointer.HasQuestion || _pointer.PointsAtPanel)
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
