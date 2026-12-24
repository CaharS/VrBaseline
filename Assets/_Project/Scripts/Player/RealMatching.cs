using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Moves the player so that something in their real room is where the experience has the same: at the start, when it is
    // not far, and whenever they take hold of the real one near its double. Nothing holds it there afterwards. It ends as
    // soon as the player goes elsewhere without walking there for real.
    // Runs before everything else that looks at the player in this frame.
    [DefaultExecutionOrder(-295)]
    public class RealMatching : MonoBehaviour
    {
        // They count as one until they are this far apart.
        const float Apart = 0.05f;
        const float ApartTurn = 3f;
        // Less than this is nothing to close the eyes for.
        const float Unseen = 0.03f;
        const float UnseenTurn = 2f;
        const float BlinkTime = 0.35f;

        static readonly List<IRealPlace> s_Places = new List<IRealPlace>();

        static RealMatching s_Current;

        [SerializeField] PlayerRig _rig;
        [SerializeField] RealFurniture _furniture;
        [SerializeField] RealTouch _touch;
        [SerializeField] Transform _head;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;

        Transform _origin;
        Transform _room;
        IRealPlace _place;
        // Of the room, seen from the place.
        Pose _fit;
        RealThing _held;

        // The one that is where its double is; null when none is.
        public RealThing Matched { get; private set; }

        public static void Register(IRealPlace place) => s_Places.Add(place);

        public static void Unregister(IRealPlace place)
        {
            s_Places.Remove(place);
            if (s_Current != null && s_Current._place == place)
                s_Current.Release();
        }

        // Whether the player has the real one of it at hand.
        public static bool IsMatched(Transform frame) => s_Current != null && s_Current._place != null && s_Current._place.Frame == frame;

        void Awake()
        {
            _origin = _rig.transform;
            _room = _furniture.transform;
        }

        void OnEnable()
        {
            s_Current = this;
            _respawner.Respawned += OnRespawned;
            _furniture.Changed += OnFurnitureChanged;
        }

        void OnDisable()
        {
            _respawner.Respawned -= OnRespawned;
            _furniture.Changed -= OnFurnitureChanged;
            Release();
            if (s_Current == this)
                s_Current = null;
        }

        // The player stands at the start now, and may as well stand a little beside it.
        void OnRespawned()
        {
            Release();
            List<RealThing> things = _furniture.Room.things;
            float least = Mathf.Infinity;
            IRealPlace best = null;
            RealThing real = null;
            Pose room = default;
            for (int i = 0; i < things.Count; i++)
            {
                IRealPlace place = Nearest(things[i], true, ref least, ref room);
                if (place == null)
                    continue;
                best = place;
                real = things[i];
            }
            if (best != null)
                Match(best, real, room);
        }

        // Measured again: the same two belong together, if they still can.
        void OnFurnitureChanged()
        {
            RealThing thing = Matched;
            Release();
            if (thing != null && _furniture.Room.things.Contains(thing))
                Fit(thing);
        }

        void Update()
        {
            if (_place != null && !StillFits())
                Release();
            RealThing held = _touch.Held;
            if (held != null && held != _held && !_rig.IsSupported && !_rig.IsFalling)
                Fit(held);
            _held = held;
            _rig.SetHoldsDouble(held != null && held == Matched);
        }

        void Fit(RealThing thing)
        {
            float least = Mathf.Infinity;
            Pose room = default;
            IRealPlace place = Nearest(thing, false, ref least, ref room);
            if (place == null)
                return;
            Release();
            bool seen = Vector3.Distance(room.position, _room.position) > Unseen || Quaternion.Angle(room.rotation, _room.rotation) > UnseenTurn;
            Match(place, thing, room);
            if (!seen)
                return;
            _fader.FadeTo(1f, 0f);
            _fader.FadeTo(0f, BlinkTime);
        }

        // The double that the player has to be moved least for, nearer than the least so far.
        IRealPlace Nearest(RealThing thing, bool turns, ref float least, ref Pose room)
        {
            if (_rig.IsEditing || _rig.IsVehicle)
                return null;
            IRealPlace nearest = null;
            var now = new Pose(_room.position, _room.rotation);
            for (int i = 0; i < s_Places.Count; i++)
            {
                IRealPlace place = s_Places[i];
                Transform frame = place.Frame;
                if (place.Kind != thing.kind || !frame.gameObject.activeInHierarchy
                    || !RealFit.TryFind(thing, new Pose(frame.position, frame.rotation), place.Size, now, _head.position, turns, out Pose fitted, out float moved)
                    || moved > place.Reach || moved >= least || !IsFree(frame.position, fitted))
                    continue;
                least = moved;
                nearest = place;
                room = fitted;
            }
            return nearest;
        }

        // No wall between it and where the head would be.
        bool IsFree(Vector3 place, Pose room)
        {
            Vector3 eyes = room.position + room.rotation * _furniture.ToRoom(_head.position);
            return !Physics.Linecast(new Vector3(place.x, eyes.y, place.z), eyes, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
        }

        void Match(IRealPlace place, RealThing thing, Pose room)
        {
            Quaternion turn = room.rotation * Quaternion.Inverse(_room.rotation);
            _origin.SetPositionAndRotation(room.position + turn * (_origin.position - _room.position), turn * _origin.rotation);
            Physics.SyncTransforms();
            _place = place;
            _fit = Seen(place.Frame);
            Matched = thing;
            place.SetMatched(true);
        }

        void Release()
        {
            if (_place != null && _place as Object != null)
                _place.SetMatched(false);
            _place = null;
            Matched = null;
            if (_rig != null)
                _rig.SetHoldsDouble(false);
        }

        bool StillFits()
        {
            if (_place as Object == null || !_place.Frame.gameObject.activeInHierarchy || _rig.IsEditing || _rig.IsVehicle)
                return false;
            Pose now = Seen(_place.Frame);
            return (now.position - _fit.position).sqrMagnitude < Apart * Apart && Quaternion.Angle(now.rotation, _fit.rotation) < ApartTurn;
        }

        // In metres, however large the object is.
        Pose Seen(Transform frame)
        {
            Quaternion back = Quaternion.Inverse(frame.rotation);
            return new Pose(back * (_room.position - frame.position), back * _room.rotation);
        }

        // Keeps Play mode clean when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            s_Places.Clear();
            s_Current = null;
        }
    }
}
