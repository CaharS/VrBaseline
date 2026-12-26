using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // A stick on a ball joint: leans to every side under the hand that holds it. Works in its parent's space, so it
    // behaves the same inside something that moves.
    [CatalogBehaviour("joystick", typeof(JoystickSettings), Description = "Leans to every side while it is held and gives two values. The trigger on it can do one more thing.",
        Motion = ObjectMotion.Anchored)]
    public class Joystick : XRBaseInteractable, ICatalogBehaviour, IPortProvider
    {
        // A hand lower than this above the joint would swing the stick around with the smallest move.
        const float MinArm = 0.08f;
        // Full leans per second.
        const float SpringSpeed = 6f;

        readonly ValuePort _side = new ValuePort();
        readonly ValuePort _forward = new ValuePort();
        readonly EventPort _trigger = new EventPort();
        readonly EventPort _grabbed = new EventPort();
        readonly EventPort _released = new EventPort();

        JoystickSettings _settings = new JoystickSettings();
        Transform _transform;
        Vector3 _restPosition;
        Quaternion _restRotation;
        IXRSelectInteractor _hand;
        Vector3 _localGrabPoint;
        // Where the hand was when it took the stick, and how far the stick leaned then.
        Vector3 _grabbedAt;
        Vector2 _grabbedLean;
        // To the side and forward, in degrees.
        Vector2 _lean;

        public Vector2 Value => new Vector2(_side.Value, _forward.Value);

        public void Configure(object settings)
        {
            _settings = (JoystickSettings)settings;
            if (_transform == null && GetComponentInParent<Rigidbody>(true) == null)
                gameObject.AddComponent<Rigidbody>().isKinematic = true;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Output("side", _side, "how far it is to the side");
            ports.Output("forward", _forward, "how far it is forward");
            ports.Output("trigger", _trigger, "has its trigger pulled");
            ports.Output("grabbed", _grabbed, "is grabbed");
            ports.Output("released", _released, "is let go");
        }

        protected override void Awake()
        {
            base.Awake();
            _transform = transform;
            _restPosition = _transform.localPosition;
            _restRotation = _transform.localRotation;
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            base.IsSelectableBy(interactor) && !(interactor is XRSocketInteractor);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            _hand = args.interactorObject;
            _localGrabPoint = _transform.InverseTransformPoint(_hand.transform.position);
            _grabbedAt = InRestSpace(_hand.transform.position);
            _grabbedLean = _lean;
            _grabbed.Raise(new EventSignal(gameObject, _transform.position));
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (_hand != args.interactorObject)
                return;
            _hand = null;
            _released.Raise(new EventSignal(gameObject, _transform.position));
        }

        protected override void OnActivated(ActivateEventArgs args)
        {
            base.OnActivated(args);
            _trigger.Raise(new EventSignal(gameObject, _transform.position));
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic)
                return;

            if (_hand != null)
                FollowHand();
            else if (_settings.returnsToMiddle && _lean != Vector2.zero)
                LeanTo(Vector2.MoveTowards(_lean, Vector2.zero, _settings.maxAngle * SpringSpeed * Time.deltaTime));
        }

        void FollowHand()
        {
            Vector3 hand = _hand.transform.position;
            LeanTo(LeanFor(_grabbedAt, InRestSpace(hand), _grabbedLean, _settings.maxAngle));
            if ((hand - _transform.TransformPoint(_localGrabPoint)).sqrMagnitude > _settings.breakDistance * _settings.breakDistance)
                interactionManager.SelectCancel(_hand, this);
        }

        // Only how far the hand went counts, not where it took the stick.
        internal static Vector2 LeanFor(Vector3 grabbedAt, Vector3 hand, Vector2 grabbedLean, float maxAngle)
        {
            float arm = Mathf.Max(MinArm, grabbedAt.y);
            float side = grabbedLean.x + Mathf.Atan2(hand.x - grabbedAt.x, arm) * Mathf.Rad2Deg;
            float forward = grabbedLean.y + Mathf.Atan2(hand.z - grabbedAt.z, arm) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(side, -maxAngle, maxAngle), Mathf.Clamp(forward, -maxAngle, maxAngle));
        }

        internal static float PastDeadZone(float value, float deadZone)
        {
            float past = Mathf.InverseLerp(deadZone, 1f, Mathf.Abs(value));
            return value < 0f ? -past : past;
        }

        Vector3 InRestSpace(Vector3 world)
        {
            Transform parent = _transform.parent;
            Vector3 local = parent != null ? parent.InverseTransformPoint(world) : world;
            return Quaternion.Inverse(_restRotation) * (local - _restPosition);
        }

        void LeanTo(Vector2 lean)
        {
            _lean = lean;
            var up = new Vector3(Mathf.Tan(lean.x * Mathf.Deg2Rad), 1f, Mathf.Tan(lean.y * Mathf.Deg2Rad));
            _transform.localRotation = _restRotation * Quaternion.FromToRotation(Vector3.up, up);
            _side.Set(PastDeadZone(lean.x / _settings.maxAngle, _settings.deadZone));
            _forward.Set(PastDeadZone(lean.y / _settings.maxAngle, _settings.deadZone));
        }
    }
}
