using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace VrBaseline.Player
{
    // Where the player's real seat, table and other things are. Its own space is the real room, with the floor at 0: it goes wherever
    // the rig goes and is lifted with it in seated experiences.
    public class RealFurniture : MonoBehaviour
    {
        [SerializeField] PlayerRig _rig;
        [Tooltip("Raises the player in seated experiences.")]
        [SerializeField] Transform _stanceOffset;
        [SerializeField] Transform _head;

        readonly List<XRInputSubsystem> _tracking = new List<XRInputSubsystem>();
        Transform _transform;

        // Measured, moved or forgotten.
        public event Action Changed;

        public RealRoom Room { get; private set; } = new RealRoom();

        // The headset may have another idea of where the room is than when it was measured: the game has just started, or
        // the view was centred again.
        public bool IsDoubtful { get; set; }

        public bool HasSeat => Room.seat != null;
        public bool HasPlayer => HasSeat && Room.seat.Holds(ToRoom(_head.position));

        // In the world: where the eyes are of whoever sits upright, and which way they look.
        public Pose SeatPose => new Pose(_transform.TransformPoint(Room.seat.eyes), _transform.rotation * Quaternion.Euler(0f, Room.seat.turn, 0f));

        void Awake() => _transform = transform;

        void OnEnable()
        {
            _rig.SettingsApplied += Lift;
            Lift();
            SubsystemManager.GetSubsystems(_tracking);
            for (int i = 0; i < _tracking.Count; i++)
                _tracking[i].trackingOriginUpdated += OnCentred;
        }

        void OnDisable()
        {
            _rig.SettingsApplied -= Lift;
            for (int i = 0; i < _tracking.Count; i++)
                _tracking[i].trackingOriginUpdated -= OnCentred;
            _tracking.Clear();
        }

        void Lift() => _transform.localPosition = _stanceOffset.localPosition;

        public void Load(RealRoom room)
        {
            Room = room;
            IsDoubtful = true;
        }

        // Call after changing the room in place.
        public void Apply()
        {
            IsDoubtful = false;
            Changed?.Invoke();
        }

        // The same, but it says nothing about whether the rest is still where it was.
        public void ApplyThings() => Changed?.Invoke();

        public Vector3 ToRoom(Vector3 position) => _transform.InverseTransformPoint(position);

        public Quaternion ToRoom(Quaternion rotation) => Quaternion.Inverse(_transform.rotation) * rotation;

        public Vector3 ToWorld(Vector3 position) => _transform.TransformPoint(position);

        // The highest step below a point of the real room; null when there is none.
        public RealThing StepBelow(Vector3 point, float margin)
        {
            RealThing highest = null;
            for (int i = 0; i < Room.things.Count; i++)
            {
                RealThing thing = Room.things[i];
                if (thing.IsStep && thing.IsOver(point, margin) && (highest == null || thing.Top > highest.Top))
                    highest = thing;
            }
            return highest;
        }

        void OnCentred(XRInputSubsystem tracking) => IsDoubtful = true;
    }
}
