using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Turns or slides its object as fast as it is told, starting and stopping softly, also at its ends. Works in its
    // parent's space, so one mover can carry another. Runs before the player's seat follows it.
    [DefaultExecutionOrder(-310)]
    [CatalogBehaviour("mover", typeof(MoverSettings), Description = "Turns or slides by itself, as fast as it is told: a crane, a lift, a turntable.",
        Motion = ObjectMotion.Anchored)]
    public class Mover : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider, ICarrier
    {
        const float EndTolerance = 1e-5f;

        readonly ValuePort _value = new ValuePort();
        readonly ValuePort _moving = new ValuePort();
        readonly EventPort _reachedMax = new EventPort();
        readonly EventPort _reachedMin = new EventPort();

        MoverSettings _settings = new MoverSettings();
        Transform _transform;
        Vector3 _restPosition;
        Quaternion _restRotation;
        Vector3 _axis = Vector3.up;
        float _wanted;
        bool _powered = true;
        float _position;
        float _speed;
        float _waited;

        bool Endless => _settings.endless && _settings.motion == MechanismMotion.Rotate;

        public void Configure(object settings)
        {
            _settings = (MoverSettings)settings;
            _settings.max = Mathf.Max(_settings.min, _settings.max);
            _axis = _settings.axis.sqrMagnitude > 0f ? _settings.axis.normalized : Vector3.up;
            _wanted = _settings.atStart;
            // Colliders that move need a body above them.
            if (_transform == null && GetComponentInParent<Rigidbody>(true) == null)
                gameObject.AddComponent<Rigidbody>().isKinematic = true;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("speed", value => _wanted = Mathf.Clamp(value, -1f, 1f), "moves: 1 forward, -1 back, 0 stops");
            ports.Input("power", value => _powered = value > 0.5f, "has power", true);
            ports.Output("value", _value, "how far it is, 0 to 1");
            ports.Output("moving", _moving, "how fast it moves, 0 to 1");
            ports.Output("reachedMax", _reachedMax, "gets to its end");
            ports.Output("reachedMin", _reachedMin, "is back at its start");
        }

        void Awake()
        {
            _transform = transform;
            _restPosition = _transform.localPosition;
            _restRotation = _transform.localRotation;
            _position = Endless ? 0f : Mathf.Clamp(0f, _settings.min, _settings.max);
            Place();
        }

        void Update()
        {
            if (_settings.returns && !Endless && _powered)
                _wanted = Wanted(_settings, _position, _speed, _wanted, ref _waited, Time.deltaTime);
            float wanted = _powered ? _wanted : 0f;
            if (wanted == 0f && _speed == 0f)
                return;

            float before = _position;
            _position = Move(_settings, Endless, _position, wanted, ref _speed, Time.deltaTime);
            _moving.Set(_settings.speed > 0f ? Mathf.Abs(_speed) / _settings.speed : 0f);
            if (_position == before)
                return;
            Place();
            if (Endless)
                return;
            if (_position >= _settings.max && before < _settings.max)
                _reachedMax.Raise(new EventSignal(gameObject, _transform.position));
            else if (_position <= _settings.min && before > _settings.min)
                _reachedMin.Raise(new EventSignal(gameObject, _transform.position));
        }

        // Turns around once it has waited at its end.
        internal static float Wanted(MoverSettings settings, float position, float speed, float wanted, ref float waited, float deltaTime)
        {
            bool atEnd = speed == 0f && (wanted > 0f ? position >= settings.max : wanted < 0f && position <= settings.min);
            waited = atEnd ? waited + deltaTime : 0f;
            if (!atEnd || waited < settings.wait)
                return wanted;
            waited = 0f;
            return -wanted;
        }

        // Slows down in time to stand still at the end.
        internal static float Move(MoverSettings settings, bool endless, float position, float wanted, ref float speed, float deltaTime)
        {
            if (deltaTime <= 0f)
                return position;
            float goal = wanted * settings.speed;
            float change = settings.easeTime > 0f ? settings.speed / settings.easeTime : float.PositiveInfinity;
            float left = goal > 0f ? settings.max - position : position - settings.min;
            if (!endless && !float.IsInfinity(change))
            {
                left = Mathf.Max(0f, left);
                // Braking happens in steps, so it has to begin half a step early.
                float half = change * deltaTime * 0.5f;
                float inTime = Mathf.Min(left / deltaTime, Mathf.Sqrt(half * half + 2f * change * left) - half);
                goal = Mathf.Clamp(goal, -inTime, inTime);
            }
            speed = float.IsInfinity(change) ? goal : Mathf.MoveTowards(speed, goal, change * deltaTime);
            position += speed * deltaTime;
            if (endless)
                return Mathf.Repeat(position, 360f);

            float end = Mathf.Clamp(position, settings.min, settings.max);
            // Rounding may leave a hair.
            float close = (settings.max - settings.min) * EndTolerance;
            if (wanted > 0f && settings.max - end < close)
                end = settings.max;
            else if (wanted < 0f && end - settings.min < close)
                end = settings.min;
            if (end != position)
                speed = 0f;
            return end;
        }

        void Place()
        {
            if (_settings.motion == MechanismMotion.Slide)
                _transform.localPosition = _restPosition + _restRotation * _axis * _position;
            else
                _transform.localRotation = _restRotation * Quaternion.AngleAxis(_position, _axis);
            _value.Set(Endless ? _position / 360f : Mechanism.Normalize(_position, _settings.min, _settings.max));
        }
    }
}
