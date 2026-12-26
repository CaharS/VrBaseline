using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Held like a handle but free on one axis only: lever, door, drawer, valve, steering wheel, bowstring.
    // Works in its parent's space, so it behaves the same inside a moving vehicle or a held object.
    [CatalogBehaviour("mechanism", typeof(MechanismSettings), Description = "Turns or slides on its own track when pulled, like a door, a drawer or a lever.",
        Motion = ObjectMotion.Anchored)]
    public class Mechanism : XRBaseInteractable, ICatalogBehaviour, IWholeBehaviour, IPortProvider
    {
        const int MaxHands = 2;
        // Closer to the axis than this the hand's angle is noise.
        const float MinRadius = 0.015f;
        const float EndTolerance = 0.001f;
        // Time constant of the hand's speed, which decides how a released handle glides on.
        const float SpeedSmoothing = 0.05f;
        // Gliding slows down exponentially; after this many time constants it counts as stopped.
        const float GlideConstants = 3f;
        // Full travels per second.
        const float FastestGlide = 6f;
        const float SlowestGlide = 0.01f;

        struct Grip
        {
            public IXRSelectInteractor Hand;
            // Along the axis for Slide; direction around it for Rotate.
            public float LastOffset;
            public Vector3 LastDirection;
            // Hand position relative to the handle when grabbed, to notice a hand that left it.
            public Vector3 LocalGrabPoint;
        }

        readonly ValuePort _value = new ValuePort();
        readonly EventPort _grabbed = new EventPort();
        readonly EventPort _released = new EventPort();
        readonly EventPort _reachedMax = new EventPort();
        readonly EventPort _reachedMin = new EventPort();
        readonly Grip[] _grips = new Grip[MaxHands];

        MechanismSettings _settings = new MechanismSettings();
        Transform _transform;
        Vector3 _restPosition;
        Quaternion _restRotation;
        Vector3 _axis;
        int _gripCount;
        float _position;
        // Where the hands want it; runs past the limits so the handle stays under the hand on the way back.
        float _handPosition;
        float _drivenPosition;
        float _speed;
        bool _driven;

        public float Value => _value.Value;

        public void Configure(object settings)
        {
            _settings = (MechanismSettings)settings;
            if (_transform != null)
                ApplySettings();
            else if (GetComponentInParent<Rigidbody>(true) == null)
                gameObject.AddComponent<Rigidbody>().isKinematic = true;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Output("value", _value, "how far it is, 0 to 1");
            ports.Output("grabbed", _grabbed, "is grabbed");
            ports.Output("released", _released, "is let go");
            ports.Output("reachedMax", _reachedMax, "gets to its end");
            ports.Output("reachedMin", _reachedMin, "is back at its start");
            ports.Input("target", Drive, "goes to: 0 start, 1 end, -1 other end");
        }

        protected override void Awake()
        {
            base.Awake();
            selectMode = InteractableSelectMode.Multiple;
            _transform = transform;
            _restPosition = _transform.localPosition;
            _restRotation = _transform.localRotation;
            ApplySettings();
        }

        void ApplySettings()
        {
            _axis = _settings.axis.sqrMagnitude > 0f ? _settings.axis.normalized : Vector3.right;
            if (_settings.max < _settings.min)
                _settings.max = _settings.min;
            MoveTo(Mathf.Clamp(_settings.start, _settings.min, _settings.max), false);
        }

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            base.IsSelectableBy(interactor) && !(interactor is XRSocketInteractor)
            && (_gripCount < MaxHands || IsSelected(interactor));

        // Zero stays zero: with a range on both sides of it the value is -1..1, otherwise 0..1.
        internal static float Normalize(float position, float min, float max)
        {
            if (min < 0f && max > 0f)
                return position >= 0f ? position / max : -position / min;
            return max > min ? (position - min) / (max - min) : 0f;
        }

        internal static float Denormalize(float value, float min, float max)
        {
            if (min < 0f && max > 0f)
                return value >= 0f ? Mathf.Min(value, 1f) * max : -Mathf.Max(value, -1f) * min;
            return Mathf.Lerp(min, max, value);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            if (_gripCount == MaxHands)
                return;
            if (_gripCount == 0)
            {
                _handPosition = _position;
                _speed = 0f;
                _grabbed.Raise(new EventSignal(gameObject, _transform.position));
            }
            var grip = new Grip
            {
                Hand = args.interactorObject,
                LocalGrabPoint = _transform.InverseTransformPoint(HandPosition(args.interactorObject)),
            };
            Measure(ref grip);
            _grips[_gripCount++] = grip;
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            for (int i = 0; i < _gripCount; i++)
            {
                if (_grips[i].Hand != args.interactorObject)
                    continue;
                _grips[i] = _grips[--_gripCount];
                _grips[_gripCount] = default;
                break;
            }
            // Raised before the spring moves it, so links still see the pulled value.
            if (_gripCount == 0)
                _released.Raise(new EventSignal(gameObject, _transform.position));
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            if (updatePhase != XRInteractionUpdateOrder.UpdatePhase.Dynamic)
                return;

            if (_gripCount > 0)
                FollowHands();
            else if (_settings.returnsToStart || _driven)
                MoveFreely();
            else if (_speed != 0f)
                MoveTo(Glide(_settings, _position, ref _speed, Time.deltaTime), true);
        }

        void FollowHands()
        {
            float sum = 0f;
            for (int i = 0; i < _gripCount; i++)
                sum += Measure(ref _grips[i]);
            _handPosition += sum / _gripCount;
            float before = _position;
            MoveTo(Mathf.Clamp(_handPosition, _settings.min, _settings.max), true);
            if (Time.deltaTime > 0f)
                _speed = Mathf.Lerp(_speed, (_position - before) / Time.deltaTime, 1f - Mathf.Exp(-Time.deltaTime / SpeedSmoothing));

            float limit = _settings.breakDistance * _settings.breakDistance;
            for (int i = _gripCount - 1; i >= 0; i--)
            {
                Vector3 handle = _transform.TransformPoint(_grips[i].LocalGrabPoint);
                if ((HandPosition(_grips[i].Hand) - handle).sqrMagnitude > limit)
                    interactionManager.SelectCancel(_grips[i].Hand, this);
            }
        }

        void MoveFreely()
        {
            float goal = _driven ? _drivenPosition : _settings.start;
            goal = Mathf.Clamp(goal, _settings.min, _settings.max);
            if (_position == goal)
                return;
            float step = (_settings.max - _settings.min) * _settings.moveSpeed * Time.deltaTime;
            MoveTo(Mathf.MoveTowards(_position, goal, step), true);
        }

        // Moves on with the speed the hand gave it, slower and slower, up to the next end.
        internal static float Glide(MechanismSettings settings, float position, ref float speed, float deltaTime)
        {
            if (settings.glide <= 0f)
            {
                speed = 0f;
                return position;
            }
            float range = settings.max - settings.min;
            speed = Mathf.Clamp(speed, -range * FastestGlide, range * FastestGlide);
            float wanted = position + speed * deltaTime;
            position = Mathf.Clamp(wanted, settings.min, settings.max);
            speed = position == wanted ? speed * Mathf.Exp(-deltaTime * GlideConstants / settings.glide) : 0f;
            if (Mathf.Abs(speed) < range * SlowestGlide)
                speed = 0f;
            return position;
        }

        // How far the hand moved along the axis since the last call.
        float Measure(ref Grip grip)
        {
            Vector3 hand = HandPosition(grip.Hand);
            Transform parent = _transform.parent;
            Vector3 local = parent != null ? parent.InverseTransformPoint(hand) : hand;
            Vector3 axis = _restRotation * _axis;
            Vector3 offset = local - _restPosition;

            if (_settings.motion == MechanismMotion.Slide)
            {
                float along = Vector3.Dot(offset, axis);
                float moved = along - grip.LastOffset;
                grip.LastOffset = along;
                return moved;
            }

            Vector3 direction = Vector3.ProjectOnPlane(offset, axis);
            if (direction.sqrMagnitude < MinRadius * MinRadius)
                return 0f;
            float turned = grip.LastDirection == Vector3.zero ? 0f : Vector3.SignedAngle(grip.LastDirection, direction, axis);
            grip.LastDirection = direction;
            return turned;
        }

        static Vector3 HandPosition(IXRSelectInteractor hand) => hand.transform.position;

        void Drive(float value)
        {
            _driven = true;
            _drivenPosition = Denormalize(value, _settings.min, _settings.max);
        }

        void MoveTo(float position, bool raiseEnds)
        {
            float before = _position;
            _position = position;
            if (_settings.motion == MechanismMotion.Slide)
                _transform.localPosition = _restPosition + _restRotation * _axis * position;
            else
                _transform.localRotation = _restRotation * Quaternion.AngleAxis(position, _axis);
            _value.Set(Normalize(position, _settings.min, _settings.max));

            if (!raiseEnds)
                return;
            float tolerance = (_settings.max - _settings.min) * EndTolerance;
            if (position >= _settings.max - tolerance && before < _settings.max - tolerance)
                _reachedMax.Raise(new EventSignal(gameObject, _transform.position));
            else if (position <= _settings.min + tolerance && before > _settings.min + tolerance)
                _reachedMin.Raise(new EventSignal(gameObject, _transform.position));
        }
    }
}
