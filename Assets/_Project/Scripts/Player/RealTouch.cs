using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VrBaseline.Player
{
    // Knows which of the things in the player's real room each controller touches, and whether its grip is pressed there.
    public class RealTouch : MonoBehaviour
    {
        // From the controller to the surface. What is touched stays so until the hand is a little further away.
        const float Touches = 0.05f;
        const float LetsGo = 0.09f;

        [SerializeField] RealFurniture _furniture;
        [SerializeField] PlayerRig _rig;
        [SerializeField] NearFarInteractor[] _interactors;
        [Tooltip("The controllers of these interactors.")]
        [SerializeField] Transform[] _hands;

        RealThing[] _touched;
        bool[] _holds;

        // Null when there is no player.
        public static RealTouch Current { get; private set; }

        // Null while neither hand holds on to anything real.
        public RealThing Held
        {
            get
            {
                for (int i = 0; i < _hands.Length; i++)
                {
                    if (_holds[i])
                        return _touched[i];
                }
                return null;
            }
        }

        // Kind: null for any. Where: the hand that does, one that holds before one that only touches.
        public bool Find(RealThingKind? kind, out bool holds, out Vector3 where)
        {
            int found = -1;
            for (int i = 0; i < _hands.Length; i++)
            {
                if (_touched[i] != null && (kind == null || _touched[i].kind == kind) && (found < 0 || _holds[i]))
                    found = i;
            }
            holds = found >= 0 && _holds[found];
            where = found >= 0 ? _hands[found].position : default;
            return found >= 0;
        }

        void Awake()
        {
            _touched = new RealThing[_hands.Length];
            _holds = new bool[_hands.Length];
        }

        void OnEnable() => Current = this;

        void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        void Update()
        {
            for (int i = 0; i < _hands.Length; i++)
            {
                _touched[i] = _rig.IsEditing || _rig.IsVehicle ? null : TouchedBy(_hands[i], _touched[i]);
                // Something of the world in this hand is what the grip holds.
                _holds[i] = _touched[i] != null && !_interactors[i].hasSelection && _interactors[i].selectInput.ReadIsPerformed();
            }
        }

        // With either end of what is in the hand.
        RealThing TouchedBy(Transform hand, RealThing before)
        {
            Vector3 middle = _furniture.ToRoom(hand.position);
            Vector3 end = _furniture.ToRoom(hand.TransformPoint(FurnitureMeasuring.HandToEnd));
            RealThing nearest = null;
            float least = float.MaxValue;
            var things = _furniture.Room.things;
            for (int i = 0; i < things.Count; i++)
            {
                float distance = Mathf.Min(things[i].DistanceToTouch(middle), things[i].DistanceToTouch(end));
                if (distance > (things[i] == before ? LetsGo : Touches) || distance >= least)
                    continue;
                least = distance;
                nearest = things[i];
            }
            return nearest;
        }

        // Keeps Play mode clean when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Current = null;
    }
}
