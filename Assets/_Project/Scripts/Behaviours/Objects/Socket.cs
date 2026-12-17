using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Objects
{
    // A place an object snaps into when released nearby; XRI shows the preview while it is held close.
    // Works anywhere, including parented to the player rig, where it travels with the player.
    public class Socket : XRSocketInteractor, IXRSelectFilter
    {
        public const string AnyTag = "all";

        [Tooltip("Objects with one of these tags fit. \"all\" accepts every object; an empty list accepts none.")]
        [SerializeField] string[] _acceptTags = { AnyTag };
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
        bool _acceptsAny;
        Transform _defaultAttach;
        Transform _placedAttach;

        public bool Locked { get => _locked; set => _locked = value; }
        public bool PullResistance { get => _pullResistance; set => _pullResistance = value; }
        public float HoldKg { get => _holdKg; set => _holdKg = Mathf.Max(0f, value); }
        public bool SlipWhenTooWeak { get => _slipWhenTooWeak; set => _slipWhenTooWeak = value; }
        public bool KeepPlacedPose { get => _keepPlacedPose; set => _keepPlacedPose = value; }
        public string[] AcceptTags => _acceptTags;

        bool IXRSelectFilter.canProcess => isActiveAndEnabled;

        protected override void Awake()
        {
            base.Awake();
            CacheAcceptTags();
            _defaultAttach = attachTransform;
            _placedAttach = new GameObject("[Placed] Attach").transform;
            _placedAttach.SetParent(transform, false);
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
            CacheAcceptTags();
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
        }

        bool IXRSelectFilter.Process(IXRSelectInteractor interactor, IXRSelectInteractable interactable) =>
            !_locked || ReferenceEquals(interactor, this) || !IsSelecting(interactable);

        bool Accepts(IXRInteractable interactable)
        {
            if (_acceptsAny)
                return true;
            if (!_accepts.TryGetValue(interactable, out bool accepted))
            {
                accepted = interactable.transform.TryGetComponent(out ObjectTags tags) && HasCommonTag(tags);
                _accepts.Add(interactable, accepted);
            }
            return accepted;
        }

        bool HasCommonTag(ObjectTags tags)
        {
            for (int i = 0; i < _acceptTags.Length; i++)
            {
                if (tags.Has(_acceptTags[i]))
                    return true;
            }
            return false;
        }

        void CacheAcceptTags()
        {
            _accepts.Clear();
            _acceptsAny = false;
            for (int i = 0; i < _acceptTags.Length; i++)
            {
                if (string.Equals(_acceptTags[i], AnyTag, StringComparison.OrdinalIgnoreCase))
                    _acceptsAny = true;
            }
        }
    }
}
