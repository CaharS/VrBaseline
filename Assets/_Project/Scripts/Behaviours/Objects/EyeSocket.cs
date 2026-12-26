using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Where the player's eyes are: they see through an eyepiece that is held here, and wear one that is let go here.
    public class EyeSocket : Socket
    {
        [SerializeField] PlayerRig _rig;
        [SerializeField] ViewEffects _view;

        Eyepiece _used;

        protected override void OnEnable()
        {
            base.OnEnable();
            _rig.SettingsApplied += Apply;
            Apply();
        }

        protected override void OnDisable()
        {
            _rig.SettingsApplied -= Apply;
            Use(null);
            base.OnDisable();
        }

        // There is nothing to put on while building.
        void Apply() => socketActive = !_rig.IsEditing && _rig.Settings != null && _rig.Settings.grab;

        protected override bool Fits(Transform candidate) => candidate.TryGetComponent(out Eyepiece _);

        public override bool CanSelect(IXRSelectInteractable interactable) =>
            base.CanSelect(interactable) && interactable.transform.TryGetComponent(out Eyepiece eyepiece) && eyepiece.Settings.wearable;

        void LateUpdate()
        {
            Eyepiece found = null;
            if (socketActive && hasSelection)
                interactablesSelected[0].transform.TryGetComponent(out found);
            else if (socketActive)
                found = HeldToTheEyes();
            if (found != _used)
                Use(found);
        }

        // One that only lies or falls there is not looked through.
        Eyepiece HeldToTheEyes()
        {
            for (int i = 0; i < interactablesHovered.Count; i++)
            {
                if (interactablesHovered[i] is IXRSelectInteractable { isSelected: true } held && held.transform.TryGetComponent(out Eyepiece eyepiece))
                    return eyepiece;
            }
            return null;
        }

        void Use(Eyepiece eyepiece)
        {
            if (_used != null)
                _used.Use(false);
            _used = eyepiece;
            if (eyepiece == null)
            {
                if (_view != null)
                    _view.LookPast();
                return;
            }
            eyepiece.Use(true);
            _view.LookThrough(eyepiece.Settings.filter, eyepiece.Settings.strength, eyepiece.Settings.zoom);
        }
    }
}
