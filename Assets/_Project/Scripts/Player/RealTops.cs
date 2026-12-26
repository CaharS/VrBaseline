using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VrBaseline.Player
{
    // What the player puts down on a table, chair or step of their own room stays on it and comes along with it. Nothing
    // else in the world meets these, or a walking player would sweep it all away. A child of the real room without an
    // offset, on a layer that meets nothing. Runs after everything that moves the player.
    [DefaultExecutionOrder(190)]
    [RequireComponent(typeof(Rigidbody))]
    public class RealTops : MonoBehaviour
    {
        const float Thickness = 0.1f;
        // How far the middle of something may be beside the top, and how far its lowest point below it.
        const float Beside = 0.05f;
        const float Below = 0.08f;
        // Something let go beside a top may still fly or slide onto it.
        const float Flight = 1f;

        sealed class Rider
        {
            public Rigidbody Body;
            // Null for something that cannot be taken in the hand.
            public IXRSelectInteractable Interactable;
            public readonly List<Collider> Colliders = new List<Collider>();
            // Null until it is over one of them.
            public RealThing On;
            public float Until;
        }

        [SerializeField] RealFurniture _furniture;
        [SerializeField] PlayerRig _rig;
        [SerializeField] XRBaseInteractor[] _interactors;

        readonly List<Rider> _riders = new List<Rider>();
        readonly List<BoxCollider> _tops = new List<BoxCollider>();
        Transform _transform;
        Pose _last;
        // What the tops were made for; null when that has changed.
        RealRoom _built;

        // Whether something of the world lies on it.
        public bool IsUsed(RealThing thing)
        {
            for (int i = 0; i < _riders.Count; i++)
            {
                if (_riders[i].On == thing)
                    return true;
            }
            return false;
        }

        void Awake()
        {
            _transform = transform;
            _last = new Pose(_transform.position, _transform.rotation);
        }

        void OnEnable()
        {
            _furniture.Changed += OnChanged;
            for (int i = 0; i < _interactors.Length; i++)
                _interactors[i].selectExited.AddListener(OnPutDown);
        }

        void OnDisable()
        {
            _furniture.Changed -= OnChanged;
            for (int i = 0; i < _interactors.Length; i++)
                _interactors[i].selectExited.RemoveListener(OnPutDown);
            for (int i = _riders.Count - 1; i >= 0; i--)
                LetGo(i);
        }

        void OnChanged() => _built = null;

        void OnPutDown(SelectExitEventArgs args)
        {
            IXRSelectInteractable interactable = args.interactableObject;
            if (!interactable.isSelected && interactable.transform.TryGetComponent(out Rigidbody body))
                Accept(body);
        }

        // It may come to lie on one of them.
        public void Accept(Rigidbody body)
        {
            for (int i = 0; i < _riders.Count; i++)
            {
                if (_riders[i].Body != body)
                    continue;
                _riders[i].Until = Time.time + Flight;
                return;
            }
            body.TryGetComponent(out IXRSelectInteractable interactable);
            var rider = new Rider { Body = body, Interactable = interactable, Until = Time.time + Flight };
            foreach (Collider collider in body.GetComponentsInChildren<Collider>())
            {
                if (!collider.isTrigger && collider.attachedRigidbody == body)
                    rider.Colliders.Add(collider);
            }
            _riders.Add(rider);
        }

        void Build()
        {
            _built = _furniture.Room;
            int count = 0;
            List<RealThing> things = _furniture.Room.things;
            for (int i = 0; i < things.Count; i++)
            {
                RealThing thing = things[i];
                if (!thing.HasTop)
                    continue;
                if (count == _tops.Count)
                    _tops.Add(CreateTop());
                float thickness = Mathf.Min(Thickness, thing.size.y);
                BoxCollider top = _tops[count++];
                top.size = new Vector3(thing.size.x, thickness, thing.size.z);
                top.transform.SetLocalPositionAndRotation(new Vector3(thing.position.x, thing.Top - thickness * 0.5f, thing.position.z), thing.Rotation);
            }
            for (int i = 0; i < _tops.Count; i++)
                _tops[i].enabled = i < count;
        }

        BoxCollider CreateTop()
        {
            var top = new GameObject("Top").AddComponent<BoxCollider>();
            top.gameObject.layer = PlayerRig.RealThingsLayer;
            top.transform.SetParent(_transform, false);
            return top;
        }

        void FixedUpdate()
        {
            // Vehicles move the player in this step: what lies on a table must be there before anyone asks where it is.
            Carry();
            if (_riders.Count == 0)
                return;
            if (_built != _furniture.Room)
                Build();
            bool gone = _rig.IsEditing || _rig.Settings.realThings == RealThingsLook.Hidden || _furniture.Room.contact == RealThingsContact.Nothing;
            for (int i = _riders.Count - 1; i >= 0; i--)
            {
                Rider rider = _riders[i];
                bool taken = gone || rider.Body == null || rider.Interactable is { isSelected: true };
                RealThing below = taken || rider.Body.isKinematic ? null : Under(rider);
                if (below == null && (taken || rider.On != null || Time.time > rider.Until))
                {
                    LetGo(i);
                    continue;
                }
                if (below != null && rider.On == null)
                    rider.Body.includeLayers |= 1 << PlayerRig.RealThingsLayer;
                rider.On = below;
            }
        }

        // The highest top that it is above.
        RealThing Under(Rider rider)
        {
            float lowest = float.MaxValue;
            for (int i = 0; i < rider.Colliders.Count; i++)
            {
                if (rider.Colliders[i] != null && rider.Colliders[i].enabled)
                    lowest = Mathf.Min(lowest, rider.Colliders[i].bounds.min.y);
            }
            Vector3 middle = rider.Body.worldCenterOfMass;
            middle = _furniture.ToRoom(new Vector3(middle.x, lowest, middle.z));
            RealThing highest = null;
            List<RealThing> things = _furniture.Room.things;
            for (int i = 0; i < things.Count; i++)
            {
                RealThing thing = things[i];
                if (thing.HasTop && middle.y > thing.Top - Below && thing.IsOver(middle, Beside) && (highest == null || thing.Top > highest.Top))
                    highest = thing;
            }
            return highest;
        }

        void LetGo(int index)
        {
            Rigidbody body = _riders[index].Body;
            if (body != null && _riders[index].On != null)
            {
                body.includeLayers &= ~(1 << PlayerRig.RealThingsLayer);
                body.WakeUp();
            }
            _riders.RemoveAt(index);
        }

        void LateUpdate() => Carry();

        void Carry()
        {
            var place = new Pose(_transform.position, _transform.rotation);
            // Compared with ==, a slow turn would count as none.
            if (place.position.Equals(_last.position) && place.rotation.Equals(_last.rotation))
                return;
            Quaternion turn = place.rotation * Quaternion.Inverse(_last.rotation);
            for (int i = 0; i < _riders.Count; i++)
            {
                Rigidbody body = _riders[i].Body;
                if (body == null || _riders[i].On == null)
                    continue;
                Vector3 position = place.position + turn * (body.position - _last.position);
                Quaternion rotation = turn * body.rotation;
                body.position = position;
                body.rotation = rotation;
                body.transform.SetPositionAndRotation(position, rotation);
                body.linearVelocity = turn * body.linearVelocity;
                body.angularVelocity = turn * body.angularVelocity;
            }
            _last = place;
        }
    }
}
