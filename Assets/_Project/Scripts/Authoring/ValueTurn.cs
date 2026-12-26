using UnityEngine;
using UnityEngine.EventSystems;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // On a value of a panel: while it is held the pointing hand is a slider and a knob for it. Letting go
    // without having moved is an ordinary press.
    public sealed class ValueTurn : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        // Each change builds the object again.
        const float Interval = 0.05f;
        const float RestTime = 0.2f;
        const float ShortestReach = 0.25f;
        const float LongestReach = 0.8f;
        const float Tick = 0.2f;

        readonly HandTurn _turn = new HandTurn();
        IPanelPointer _pointer;
        IValueTurner _owner;
        int _place;
        bool _held;
        float _next;
        float _restAt;
        bool _rests;

        // Since it was last pressed, so that letting go is not a press as well.
        public bool WasTurned { get; private set; }

        public static ValueTurn Add(GameObject value, IPanelPointer pointer, IValueTurner owner, int place)
        {
            var turn = value.AddComponent<ValueTurn>();
            turn._pointer = pointer;
            turn._owner = owner;
            turn._place = place;
            return turn;
        }

        void OnDisable() => Stop();

        public void OnPointerDown(PointerEventData eventData)
        {
            Stop();
            WasTurned = false;
            _held = true;
            _pointer.IsTurning = true;
            Transform hand = _pointer.PointingHand;
            Transform space = hand.parent;
            float reach = space.InverseTransformVector(transform.position - hand.position).magnitude;
            _turn.HasTenths = false;
            _turn.Begin(PoseOf(hand), Mathf.Clamp(reach, ShortestReach, LongestReach),
                space.InverseTransformDirection(transform.right),
                // Panels lean back, so up is between what that looks like on them and what the arm calls up.
                (space.InverseTransformDirection(transform.up) + Vector3.up).normalized);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_held && WasTurned)
                Send();
            Stop();
        }

        void Update()
        {
            if (!_held)
                return;
            _turn.Move(PoseOf(_pointer.PointingHand), Time.unscaledDeltaTime);
            if (!_turn.IsTurning)
                return;
            if (!WasTurned)
            {
                WasTurned = true;
                _turn.HasTenths = _owner.StartTurn(_place);
                _pointer.Buzz(Tick);
            }
            if (Time.unscaledTime < _next)
                return;
            _next = Time.unscaledTime + Interval;
            Send();
        }

        void Send()
        {
            int count = _turn.Take(out bool tenths);
            if (count != 0)
            {
                _rests = false;
                _restAt = Time.unscaledTime + RestTime;
                if (_owner.Turn(_place, count, tenths))
                    _pointer.Buzz(tenths ? Tick * 0.5f : Tick);
            }
            else if (!_rests && Time.unscaledTime >= _restAt)
            {
                _rests = true;
                _owner.Turn(_place, 0, false);
            }
        }

        void Stop()
        {
            if (!_held)
                return;
            _held = false;
            _pointer.IsTurning = false;
            if (WasTurned)
                _owner.EndTurn();
        }

        static Pose PoseOf(Transform hand) => new Pose(hand.localPosition, hand.localRotation);
    }
}
