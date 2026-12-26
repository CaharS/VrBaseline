using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Transformers;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Physical: collides while held and is pulled by a force-limited hand, so mass matters.
    // Kinematic: cheap, passes through while held, ignores weight.
    // XRI still computes the target pose (dynamic attach, grip point, two-hand rotation); this drives the body.
    [CatalogBehaviour("grabbable", typeof(GrabbableSettings), Description = "Can be picked up, carried and thrown.",
        Motion = ObjectMotion.Free)]
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
    public class Grabbable : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider
    {
        const float DefaultOneHandLiftKg = 12f;
        // Dragging along a surface takes less effort than lifting.
        const float DragStrengthFactor = 2f;
        // Lever arm used to turn hand force into twisting strength.
        const float TorqueArm = 0.2f;
        // A throw can add at most the velocity the hands could give the mass in this time.
        const float ThrowImpulseTime = 0.2f;
        const float UnlimitedThrowSpeed = 50f;
        // A light object catches up within this time; a tracking glitch must not make it slip.
        const float SlipTime = 0.15f;
        // Pulled this far from its socket, the object is out.
        const float SocketBreakDistance = 0.05f;

        [SerializeField] GrabStyle _style = GrabStyle.Physical;
        [Tooltip("Optional fixed grip, e.g. a handle. When empty the object is held where it was grabbed.")]
        [SerializeField] Transform _gripPoint;
        [SerializeField] bool _throwable = true;
        [Tooltip("Continuous collision for fast objects such as balls.")]
        [SerializeField] bool _fast;
        [SerializeField] float _throwSmoothing = 0.25f;
        [Tooltip("When the hand stays this far above a too-heavy object, the object slips out of the hand.")]
        [SerializeField] float _slipHeight = 0.25f;

        readonly EventPort _grabbed = new EventPort();
        readonly EventPort _released = new EventPort();
        readonly ValuePort _held = new ValuePort();

        Rigidbody _body;
        XRGrabInteractable _grab;
        bool _simulate = true;
        bool _gravity = true;
        bool _weight = true;
        float _liftForcePerHand = DefaultOneHandLiftKg * 9.81f;
        int _maxHands;
        int _restoreThrowAfterFrame = -1;
        float _stretchTime;
        // Locomotion moves the whole rig; a held object rides along with it instead of being pulled by
        // the hand, so walking, turning and teleporting never fight the weight limit.
        Transform _carryFrame;
        Vector3 _lastFramePosition;
        Quaternion _lastFrameRotation;
        bool _carrying;
        // Set while a hand pulls the object out of a socket that resists.
        Transform _anchor;
        Vector3 _anchorLocalPosition;
        Quaternion _anchorLocalRotation;
        float _anchorHold;
        bool _anchorSlip;

        public void Configure(object settings)
        {
            var grab = (GrabbableSettings)settings;
            _style = grab.style;
            _throwable = grab.throwable;
            _fast = grab.fast;
            _throwSmoothing = grab.throwSmoothing;
            _slipHeight = grab.slipHeight;
            if (grab.fixedGrip)
            {
                if (_gripPoint == null)
                {
                    _gripPoint = new GameObject("Grip Point").transform;
                    _gripPoint.SetParent(transform, false);
                }
                _gripPoint.SetLocalPositionAndRotation(grab.gripPosition, Quaternion.Euler(grab.gripRotation));
            }
            else if (_gripPoint != null)
            {
                Destroy(_gripPoint.gameObject);
                _gripPoint = null;
            }
            if (_grab != null)
                ApplySetup();
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Output("grabbed", _grabbed, "is picked up");
            ports.Output("released", _released, "is let go");
            ports.Output("held", _held, "is held", true);
        }

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _grab = GetComponent<XRGrabInteractable>();
            if (!TryGetComponent(out XRGeneralGrabTransformer transformer))
                transformer = gameObject.AddComponent<XRGeneralGrabTransformer>();
            transformer.allowTwoHandedRotation = XRGeneralGrabTransformer.TwoHandedRotationMode.FirstHandDirectedTowardsSecondHand;
            transformer.allowTwoHandedScaling = false;
            ApplySetup();
        }

        void OnEnable()
        {
            ObjectRules.Changed += ApplyRules;
            ApplyRules();
            _grab.selectEntered.AddListener(OnGrabbed);
            _grab.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            ObjectRules.Changed -= ApplyRules;
            _grab.selectEntered.RemoveListener(OnGrabbed);
            _grab.selectExited.RemoveListener(OnReleased);
        }

        void ApplyRules()
        {
            SetPhysics(ObjectRules.Simulate, ObjectRules.Gravity);
            SetWeight(ObjectRules.Weight, ObjectRules.OneHandLiftKg);
        }

        void SetPhysics(bool simulate, bool gravity)
        {
            _simulate = simulate;
            _gravity = gravity;
            if (!_grab.isSelected)
            {
                _body.useGravity = gravity;
                _body.isKinematic = !simulate;
            }
            _grab.throwOnDetach = simulate && _throwable;
        }

        void SetWeight(bool enabled, float oneHandLiftKg)
        {
            _weight = enabled;
            _liftForcePerHand = Mathf.Max(0.1f, oneHandLiftKg) * Physics.gravity.magnitude;
            UpdateThrowLimit();
        }

        // The socket keeps pulling the object back with holdForce until it is SocketBreakDistance away.
        internal void Anchor(Transform socket, float holdForce, bool slip)
        {
            Transform self = transform;
            _anchor = socket;
            _anchorLocalPosition = socket.InverseTransformPoint(self.position);
            _anchorLocalRotation = Quaternion.Inverse(socket.rotation) * self.rotation;
            _anchorHold = holdForce;
            _anchorSlip = slip;
        }

        void ApplySetup()
        {
            bool physical = _style == GrabStyle.Physical;
            _grab.selectMode = InteractableSelectMode.Multiple;
            _grab.movementType = physical
                ? XRBaseInteractable.MovementType.VelocityTracking
                : XRBaseInteractable.MovementType.Instantaneous;
            // Tracking stays on so XRI computes the full target pose, but with zero gain it leaves the
            // velocity alone and FixedUpdate below moves the body.
            if (physical)
            {
                _grab.velocityDamping = 0f;
                _grab.velocityScale = 0f;
                _grab.angularVelocityDamping = 0f;
                _grab.angularVelocityScale = 0f;
            }
            _grab.useDynamicAttach = _gripPoint == null;
            _grab.attachTransform = _gripPoint;
            _grab.throwOnDetach = _simulate && _throwable;
            _grab.throwSmoothingDuration = _throwSmoothing;
            _grab.limitLinearVelocity = physical;

            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = _fast
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.Discrete;
        }

        void OnGrabbed(SelectEnterEventArgs args)
        {
            // XRI turns gravity off while held; the hand force below carries the weight instead.
            if (_style == GrabStyle.Physical)
                _body.useGravity = _gravity;
            _maxHands = Mathf.Max(_maxHands, HandCount());
            UpdateThrowLimit();
            ReportHeld(args.interactorObject.transform);
            if (_carryFrame == null)
            {
                var origin = args.interactorObject.transform.GetComponentInParent<XROrigin>();
                if (origin != null)
                    _carryFrame = origin.transform;
            }
        }

        void OnReleased(SelectExitEventArgs args)
        {
            // A socket letting go re-runs XRI's rigidbody setup, which turns gravity off again.
            if (_style == GrabStyle.Physical || !_grab.isSelected)
                _body.useGravity = _gravity;
            ReportHeld(args.interactorObject.transform);
            if (_grab.isSelected)
            {
                // Only the first grab goes to the grip point. A hand left behind by the other one keeps its place.
                if (!(args.interactorObject is XRSocketInteractor))
                    _grab.useDynamicAttach = true;
                return;
            }
            _grab.useDynamicAttach = _gripPoint == null;
            _maxHands = 0;
            _stretchTime = 0f;
            _carryFrame = null;
            _anchor = null;
        }

        void Update()
        {
            // XRI applies the throw in its late update, after the frame a slip happened in.
            if (_restoreThrowAfterFrame >= 0 && Time.frameCount > _restoreThrowAfterFrame)
            {
                _restoreThrowAfterFrame = -1;
                _grab.throwOnDetach = _simulate && _throwable;
            }
        }

        void FixedUpdate()
        {
            if (_style != GrabStyle.Physical || !_grab.isSelected || _body.isKinematic)
            {
                _carrying = false;
                return;
            }

            // A socket on the rig already moved the object with the player; carrying starts from now,
            // not from when it was put in the socket.
            if (_carrying)
                Carry();
            else
                StartCarry();

            float dt = Time.fixedDeltaTime;
            int hands = HandCount();
            // Socket resistance is measured against hand strength even when the experience turns weight off.
            bool limited = _weight || _anchor != null;
            float lift = limited ? _liftForcePerHand * hands : float.PositiveInfinity;
            float drag = _anchor != null ? 1f : DragStrengthFactor;
            Pose target = _grab.GetTargetPose();
            Vector3 gravity = _body.useGravity ? Physics.gravity : Vector3.zero;

            bool stretched;
            if (_anchor != null && PullAgainstSocket(ref target, ref lift, out stretched))
            {
                // Hands too weak: the socket keeps the object; the hand may slip off.
                stretched &= _anchorSlip;
            }
            else
            {
                stretched = _weight && target.position.y - _body.position.y > _slipHeight;
            }

            Vector3 offset = target.position - _body.position;
            _stretchTime = stretched ? _stretchTime + dt : 0f;
            if (_stretchTime > SlipTime)
            {
                Slip();
                return;
            }

            // Force that would reach the target this step, then capped by what the hands can do.
            Vector3 force = _body.mass * ((offset / dt - _body.linearVelocity) / dt - gravity);
            Vector3 horizontal = new Vector3(force.x, 0f, force.z);
            horizontal = Vector3.ClampMagnitude(horizontal, lift * drag);
            force = new Vector3(horizontal.x, Mathf.Clamp(force.y, -lift, lift), horizontal.z);
            _body.AddForce(force, ForceMode.Force);

            Quaternion delta = target.rotation * Quaternion.Inverse(_body.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f)
                angle -= 360f;
            Vector3 wanted = Mathf.Abs(angle) > 0.01f && !float.IsInfinity(axis.x)
                ? axis.normalized * (angle * Mathf.Deg2Rad / dt)
                : Vector3.zero;
            Vector3 torque = InertiaTimes((wanted - _body.angularVelocity) / dt);
            torque = Vector3.ClampMagnitude(torque, lift * TorqueArm);
            _body.AddTorque(torque, ForceMode.Force);
        }

        // Returns true when the socket wins; target becomes the socket pose and the hands' gap is reported.
        bool PullAgainstSocket(ref Pose target, ref float lift, out bool stretched)
        {
            stretched = false;
            Vector3 seat = _anchor.TransformPoint(_anchorLocalPosition);
            if ((_body.position - seat).sqrMagnitude > SocketBreakDistance * SocketBreakDistance)
            {
                _anchor = null;
                return false;
            }

            lift -= _anchorHold;
            if (lift > 0f)
                return false;

            stretched = (target.position - _body.position).sqrMagnitude > _slipHeight * _slipHeight;
            target = new Pose(seat, _anchor.rotation * _anchorLocalRotation);
            lift = float.PositiveInfinity;
            return true;
        }

        void ReportHeld(Transform hand)
        {
            bool held = HandCount() > 0;
            if (held == _held.Value > 0f)
                return;
            _held.Set(held);
            (held ? _grabbed : _released).Raise(new EventSignal(gameObject, hand.position));
        }

        int HandCount()
        {
            var selecting = _grab.interactorsSelecting;
            int hands = 0;
            for (int i = 0; i < selecting.Count; i++)
            {
                if (!(selecting[i] is XRSocketInteractor))
                    hands++;
            }
            return hands;
        }

        void StartCarry()
        {
            _carrying = true;
            if (_carryFrame == null)
                return;
            _lastFramePosition = _carryFrame.position;
            _lastFrameRotation = _carryFrame.rotation;
        }

        void Carry()
        {
            if (_carryFrame == null)
                return;
            Vector3 framePosition = _carryFrame.position;
            Quaternion frameRotation = _carryFrame.rotation;
            if (framePosition == _lastFramePosition && frameRotation == _lastFrameRotation)
                return;

            Quaternion turn = frameRotation * Quaternion.Inverse(_lastFrameRotation);
            _body.position = framePosition + turn * (_body.position - _lastFramePosition);
            _body.rotation = turn * _body.rotation;
            _body.linearVelocity = turn * _body.linearVelocity;
            _body.angularVelocity = turn * _body.angularVelocity;
            _lastFramePosition = framePosition;
            _lastFrameRotation = frameRotation;
        }

        Vector3 InertiaTimes(Vector3 angularAcceleration)
        {
            Quaternion frame = _body.rotation * _body.inertiaTensorRotation;
            Vector3 local = Quaternion.Inverse(frame) * angularAcceleration;
            return frame * Vector3.Scale(local, _body.inertiaTensor);
        }

        void UpdateThrowLimit()
        {
            float hands = Mathf.Max(1, _maxHands);
            _grab.maxLinearVelocityDelta = _weight
                ? Mathf.Min(UnlimitedThrowSpeed, _liftForcePerHand * hands * ThrowImpulseTime / _body.mass)
                : UnlimitedThrowSpeed;
        }

        void Slip()
        {
            _grab.throwOnDetach = false;
            _restoreThrowAfterFrame = Time.frameCount;
            _anchor = null;
            _grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)_grab);
        }
    }
}
