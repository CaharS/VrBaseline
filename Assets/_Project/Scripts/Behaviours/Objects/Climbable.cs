using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Stays in place when gripped; the player moves instead. Ladder, branch, handle inside a vehicle.
    [CatalogBehaviour("climbable", typeof(NoSettings), Description = "Can be gripped to climb and pull yourself along.",
        Motion = ObjectMotion.Anchored)]
    public class Climbable : XRBaseInteractable, ICatalogBehaviour, IPortProvider, IStillBehaviour
    {
        readonly EventPort _grabbed = new EventPort();
        readonly EventPort _released = new EventPort();
        readonly ValuePort _held = new ValuePort();

        ClimbLocomotion _climb;

        public void Configure(object settings)
        {
        }

        public void CollectPorts(PortMap ports)
        {
            ports.Output("grabbed", _grabbed, "is grabbed");
            ports.Output("released", _released, "is let go");
            ports.Output("held", _held, "is held", true);
        }

        protected override void Awake()
        {
            base.Awake();
            selectMode = InteractableSelectMode.Multiple;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (_climb == null)
                _climb = FindAnyObjectByType<ClimbLocomotion>();
        }

        // Whoever has the real one in their hand is pulled along by that.
        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            base.IsSelectableBy(interactor) && _climb != null && !RealMatching.IsMatched(transform) && (IsSelected(interactor) || _climb.CanGrip(interactor));

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            _climb.Begin(args.interactorObject, this, transform);
            if (interactorsSelecting.Count > 1)
                return;
            _held.Set(true);
            _grabbed.Raise(new EventSignal(gameObject, args.interactorObject.transform.position));
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (_climb != null)
                _climb.End(args.interactorObject);
            if (isSelected)
                return;
            _held.Set(false);
            _released.Raise(new EventSignal(gameObject, args.interactorObject.transform.position));
        }
    }
}
