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
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // A place an object snaps into when released nearby; XRI shows the preview while it is held close.
    // Works anywhere, including parented to the player rig, where it travels with the player.
    [CatalogBehaviour("socket", typeof(SocketSettings), Description = "A place that objects snap into.")]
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
        [Tooltip("Takes a fitting object straight out of the hand. When the socket sits on a handle, the hand goes on holding the handle.")]
        [SerializeField] bool _takesFromHand;
        [Tooltip("Leaves alone what flies or rolls by; only something a hand lets go here goes in.")]
        [SerializeField] bool _onlyFromHand;
        [Tooltip("Above 0: hands take the object out only this far ahead of the socket or further, so that the handle the socket sits on stays free to grab.")]
        [SerializeField] float _takeOutAhead;
        [Tooltip("Heavier objects do not fit. 0 = any weight.")]
        [SerializeField] float _maxKg;

        readonly Dictionary<IXRInteractable, bool> _accepts = new Dictionary<IXRInteractable, bool>();
        readonly EventPort _inserted = new EventPort();
        readonly EventPort _removed = new EventPort();
        readonly ValuePort _filled = new ValuePort();
        readonly ValuePort _charge = new ValuePort();
        readonly ValuePort _amount = new ValuePort();
        IObjectSpawner _spawner;
        string _startWith;
        Transform _device;
        bool _onPlayer;
        Rigidbody _seatedBody;
        LayerMask _seatedExcludeLayers;
        Collider[] _seatedColliders;
        Collider[] _deviceColliders;
        bool _seatedLeaving;
        Transform _defaultAttach;
        Transform _placedAttach;
        IXRInteractable _brought;
        // Just taken out by a hand; not taken from it again before it has been away from here.
        IXRInteractable _takenOut;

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
            _takesFromHand = socket.takesFromHand;
            _onlyFromHand = socket.onlyFromHand;
            _takeOutAhead = socket.takeOutAhead;
            _maxKg = socket.maxKg;
            _startWith = socket.startWith;
            SetAcceptTags(socket.acceptTags);
            if (!TryGetComponent(out SphereCollider area))
                area = gameObject.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = socket.radius;
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Input("locked", value => _locked = value > 0.5f, "is locked", true);
            ports.Output("inserted", _inserted, "gets something put in", true);
            ports.Output("removed", _removed, "has something taken out", true);
            ports.Output("filled", _filled, "has something in it", true);
            // How full the resource inside is, 0..1; 0 without one.
            ports.Output("charge", _charge, "how full what is in it is");
            ports.Output("amount", _amount, "what is in it");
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
            else
            {
                _onPlayer = GetComponentInParent<PlayerRig>() != null;
                _deviceColliders = Array.Empty<Collider>();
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
            _brought = startingSelectedInteractable;
            base.Start();
        }

        // An object inside a device must not push it or the hand holding it, and one the player wears must not push the player. Collision comes back once the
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
            _charge.Set(SeatedResource != null ? SeatedResource.Fraction : 0f);
            _amount.Set(SeatedResource != null ? SeatedResource.Amount : 0f);
            if (_takenOut != null && !unsortedValidTargets.Contains(_takenOut))
                _takenOut = null;
            if (_takesFromHand && socketActive && !hasSelection && interactablesHovered.Count > 0)
                TakeFromHand(interactablesHovered[0] as IXRSelectInteractable);
        }

        // Puts an object in as if a hand had let it go here.
        public void Insert(XRBaseInteractable content)
        {
            _brought = content;
            interactionManager.SelectEnter((IXRSelectInteractor)this, content);
        }

        void TakeFromHand(IXRSelectInteractable brought)
        {
            if (brought == null || ReferenceEquals(brought, _takenOut) || !brought.isSelected
                || brought.interactorsSelecting[0] is XRSocketInteractor)
                return;
            IXRSelectInteractor hand = brought.interactorsSelecting[0];
            interactionManager.CancelInteractableSelection(brought);
            interactionManager.SelectEnter((IXRSelectInteractor)this, brought);
            Mechanism handle = GetComponentInParent<Mechanism>();
            if (handle != null && handle.IsSelectableBy(hand))
                interactionManager.SelectEnter(hand, (IXRSelectInteractable)handle);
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
            base.CanHover(interactable) && Accepts(interactable) && IsBrought(interactable);

        public override bool CanSelect(IXRSelectInteractable interactable) =>
            base.CanSelect(interactable) && Accepts(interactable) && IsBrought(interactable);

        // Held here by a hand now, or until just now.
        bool IsBrought(IXRInteractable interactable)
        {
            if (!_onlyFromHand || ReferenceEquals(interactable, _brought))
                return true;
            if (!(interactable is IXRSelectInteractable held) || !held.isSelected)
                return false;
            if (!ReferenceEquals(held.interactorsSelecting[0], this) && !(held.interactorsSelecting[0] is XRSocketInteractor))
                _brought = interactable;
            return true;
        }

        protected override void OnHoverExited(HoverExitEventArgs args)
        {
            base.OnHoverExited(args);
            if (ReferenceEquals(args.interactableObject, _brought))
                _brought = null;
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            if (args.interactableObject is XRBaseInteractable seated)
                seated.selectFilters.Add(this);

            Transform inserted = args.interactableObject.transform;
            SeatedResource = inserted.GetComponentInChildren<Resource>();
            if ((_device != null || _onPlayer) && inserted.TryGetComponent(out Rigidbody body))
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
            if (args.interactableObject.isSelected)
                _takenOut = args.interactableObject;
            SeatedResource = null;
            _seatedLeaving = _seatedBody != null;
            _filled.Set(false);
            Transform removed = args.interactableObject.transform;
            if (removed != null)
                _removed.Raise(new EventSignal(removed.gameObject, transform.position));
        }

        bool IXRSelectFilter.Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) =>
            ReferenceEquals(interactor, this) || !IsSelecting(interactable) || !_locked && CanTakeOut(interactor, interactable);

        bool CanTakeOut(IXRSelectInteractor hand, IXRSelectInteractable seated) =>
            _takeOutAhead <= 0f || hand.IsSelecting(seated)
            || transform.InverseTransformPoint(hand.GetAttachTransform(seated).position).z >= _takeOutAhead;

        protected virtual bool Fits(Transform candidate)
        {
            candidate.TryGetComponent(out ObjectTags tags);
            return TagFilter.Matches(_acceptTags, tags);
        }

        bool Accepts(IXRInteractable interactable)
        {
            if (!_accepts.TryGetValue(interactable, out bool accepted))
            {
                Transform candidate = interactable.transform;
                // A socket never takes the device it is part of.
                accepted = Fits(candidate) && !transform.IsChildOf(candidate)
                    && (_maxKg <= 0f || !candidate.TryGetComponent(out Rigidbody body) || body.mass <= _maxKg);
                _accepts.Add(interactable, accepted);
            }
            return accepted;
        }
    }
}
