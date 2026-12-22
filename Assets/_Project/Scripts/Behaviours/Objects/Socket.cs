using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Objects
{
    // A place an object snaps into when released nearby; XRI shows the preview while it is held close.
    // Works anywhere, including parented to the player rig, where it travels with the player.
    [CatalogBehaviour("socket", typeof(SocketSettings))]
    public class Socket : XRSocketInteractor, IXRSelectFilter, ICatalogBehaviour, INeedsSpawner, IPortProvider
    {
        [Tooltip("Objects with one of these tags fit. \"all\" accepts every object; an empty list accepts none.")]
        [SerializeField] string[] _acceptTags = { TagFilter.AnyTag };
        [Tooltip("A locked socket keeps its object; hands cannot take it out.")]
        [SerializeField] bool _locked;
        [Tooltip("Taking the object out needs force, like lifting this many kilograms. Hand strength comes from the experience settings, so above one hand's strength it needs two hands.")]
        [SerializeField] bool _pullResistance;
        [SerializeField] float _holdKg = 8f;
        [Tooltip("A hand too weak to pull the object out slips off it.")]
        [SerializeField] bool _slipWhenTooWeak = true;
        [Tooltip("The object stays exactly as it was put in, instead of being centred and aligned to the socket.")]
        [SerializeField] bool _keepPlacedPose;

        readonly Dictionary<IXRInteractable, bool> _accepts = new Dictionary<IXRInteractable, bool>();
        readonly EventPort _inserted = new EventPort();
        readonly EventPort _removed = new EventPort();
        readonly ValuePort _filled = new ValuePort();
        IObjectSpawner _spawner;
        string _startWith;
        Transform _device;
        Rigidbody _seatedBody;
        LayerMask _seatedExcludeLayers;
        Collider[] _seatedColliders;
        Collider[] _deviceColliders;
        bool _seatedLeaving;
        Transform _defaultAttach;
        Transform _placedAttach;

        public bool Locked { get => _locked; set => _locked = value; }
        public bool PullResistance { get => _pullResistance; set => _pullResistance = value; }
        public float HoldKg { get => _holdKg; set => _holdKg = Mathf.Max(0f, value); }
        public bool SlipWhenTooWeak { get => _slipWhenTooWeak; set => _slipWhenTooWeak = value; }
        public bool KeepPlacedPose { get => _keepPlacedPose; set => _keepPlacedPose = value; }
        public string[] AcceptTags => _acceptTags;

        // The resource of the seated object, if it has one.
        public Resource SeatedResource { get; private set; }

        // The grabbable or moving object this socket is part of; null for a fixed socket or one on the player.
        public Transform Device => _device;

        public void SetSpawner(IObjectSpawner spawner) => _spawner = spawner;

        public void Configure(object settings)
        {
            var socket = (SocketSettings)settings;
            _locked = socket.locked;
            _pullResistance = socket.pullResistance;
            HoldKg = socket.holdKg;
            _slipWhenTooWeak = socket.slipWhenTooWeak;
            _keepPlacedPose = socket.keepPlacedPose;
            _startWith = socket.startWith;
            SetAcceptTags(socket.acceptTags);
            if (!TryGetComponent(out SphereCollider area))
                area = gameObject.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = socket.radius;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("locked", value => _locked = value > 0.5f);
            ports.Output("inserted", _inserted);
            ports.Output("removed", _removed);
            ports.Output("filled", _filled);
        }

        bool IXRSelectFilter.canProcess => isActiveAndEnabled;

        protected override void Awake()
        {
            base.Awake();
            _accepts.Clear();
            var body = GetComponentInParent<Rigidbody>();
            if (body != null)
            {
                _device = body.transform;
                _deviceColliders = _device.GetComponentsInChildren<Collider>(true);
            }
            _defaultAttach = attachTransform;
            _placedAttach = new GameObject("[Placed] Attach").transform;
            _placedAttach.SetParent(transform, false);
        }

        protected override void Start()
        {
            if (!string.IsNullOrEmpty(_startWith) && _spawner != null && startingSelectedInteractable == null)
            {
                GameObject content = _spawner.Spawn(_startWith, transform.position, transform.rotation);
                if (content != null && content.TryGetComponent(out XRBaseInteractable interactable))
                    startingSelectedInteractable = interactable;
            }
            base.Start();
        }

        // An object inside a device must not push it or the hand holding it. Collision comes back once the
        // object is clear of the device, otherwise depenetration would kick both away.
        void IsolateSeated(Rigidbody body)
        {
            RestoreSeated();
            _seatedBody = body;
            _seatedExcludeLayers = body.excludeLayers;
            _seatedColliders = body.GetComponentsInChildren<Collider>();
            _seatedLeaving = false;
            body.excludeLayers = ~0;
        }

        void RestoreSeated()
        {
            if (_seatedBody != null)
                _seatedBody.excludeLayers = _seatedExcludeLayers;
            _seatedBody = null;
            _seatedColliders = null;
        }

        void Update()
        {
            if (_seatedLeaving && !SeatedOverlapsDevice())
            {
                _seatedLeaving = false;
                RestoreSeated();
            }
        }

        bool SeatedOverlapsDevice()
        {
            if (_seatedBody == null)
                return false;
            for (int i = 0; i < _seatedColliders.Length; i++)
            {
                if (_seatedColliders[i] == null)
                    continue;
                Bounds bounds = _seatedColliders[i].bounds;
                for (int d = 0; d < _deviceColliders.Length; d++)
                {
                    Collider part = _deviceColliders[d];
                    if (part != null && !part.isTrigger && part.bounds.Intersects(bounds))
                        return true;
                }
            }
            return false;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            RestoreSeated();
            _seatedLeaving = false;
        }

        // Keeping the placed pose: the socket's attach point moves to the object instead of the other way round.
        // While hovering it follows the held object, so the preview tints the object where it will stay.
        public override void ProcessInteractor(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            if (updatePhase == XRInteractionUpdateOrder.UpdatePhase.Dynamic && !hasSelection)
            {
                if (_keepPlacedPose && interactablesHovered.Count > 0)
                    FollowPlaced(interactablesHovered[0]);
                else
                    attachTransform = _defaultAttach;
            }
            base.ProcessInteractor(updatePhase);
        }

        protected override void OnSelectEntering(SelectEnterEventArgs args)
        {
            if (_keepPlacedPose)
                FollowPlaced(args.interactableObject);
            else
                attachTransform = _defaultAttach;
            base.OnSelectEntering(args);
        }

        void FollowPlaced(IXRInteractable interactable)
        {
            Transform placed = interactable.GetAttachTransform(this);
            _placedAttach.SetPositionAndRotation(placed.position, placed.rotation);
            attachTransform = _placedAttach;
        }

        public void SetAcceptTags(string[] tags)
        {
            _acceptTags = tags ?? Array.Empty<string>();
            _accepts.Clear();
        }

        public override bool CanHover(IXRHoverInteractable interactable) =>
            base.CanHover(interactable) && Accepts(interactable);

        public override bool CanSelect(IXRSelectInteractable interactable) =>
            base.CanSelect(interactable) && Accepts(interactable);

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            if (args.interactableObject is XRBaseInteractable seated)
                seated.selectFilters.Add(this);

            Transform inserted = args.interactableObject.transform;
            SeatedResource = inserted.GetComponentInChildren<Resource>();
            if (_device != null && inserted.TryGetComponent(out Rigidbody body))
                IsolateSeated(body);
            _filled.Set(true);
            _inserted.Raise(new EventSignal(inserted.gameObject, transform.position));
        }

        // Still selected by someone else here means a hand took the object out of the socket.
        protected override void OnSelectExiting(SelectExitEventArgs args)
        {
            base.OnSelectExiting(args);
            if (_pullResistance && args.interactableObject.interactorsSelecting.Count > 1 &&
                args.interactableObject.transform.TryGetComponent(out Grabbable grabbable))
            {
                grabbable.Anchor(transform, _holdKg * Physics.gravity.magnitude, _slipWhenTooWeak);
            }
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            if (args.interactableObject is XRBaseInteractable seated)
                seated.selectFilters.Remove(this);
            base.OnSelectExited(args);
            SeatedResource = null;
            _seatedLeaving = _seatedBody != null;
            _filled.Set(false);
            Transform removed = args.interactableObject.transform;
            if (removed != null)
                _removed.Raise(new EventSignal(removed.gameObject, transform.position));
        }

        bool IXRSelectFilter.Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) =>
            !_locked || ReferenceEquals(interactor, this) || !IsSelecting(interactable);

        bool Accepts(IXRInteractable interactable)
        {
            if (!_accepts.TryGetValue(interactable, out bool accepted))
            {
                Transform candidate = interactable.transform;
                candidate.TryGetComponent(out ObjectTags tags);
                // A socket never takes the device it is part of.
                accepted = TagFilter.Matches(_acceptTags, tags) && !transform.IsChildOf(candidate);
                _accepts.Add(interactable, accepted);
            }
            return accepted;
        }
    }
}
