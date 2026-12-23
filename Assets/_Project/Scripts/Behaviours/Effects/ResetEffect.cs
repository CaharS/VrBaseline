using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;

namespace VrBaseline.Behaviours.Effects
{
    // Puts this object back where it started, or sends the player to the spawn point.
    [CatalogBehaviour("reset", typeof(ResetSettings), Description = "Puts the object, or the player, back where it started.")]
    public class ResetEffect : Effect, ICatalogBehaviour
    {
        ResetSettings _settings = new ResetSettings();
        Vector3 _startPosition;
        Quaternion _startRotation;

        public void Configure(object settings) => _settings = (ResetSettings)settings;

        void Start()
        {
            _startPosition = transform.localPosition;
            _startRotation = transform.localRotation;
        }

        public override void Play(EventSignal signal)
        {
            if (_settings.target == ResetTarget.Player)
            {
                var respawner = FindAnyObjectByType<Respawner>();
                if (respawner != null)
                    respawner.Respawn();
                return;
            }

            if (TryGetComponent(out XRBaseInteractable interactable) && interactable.isSelected)
                interactable.interactionManager.CancelInteractableSelection((IXRSelectInteractable)interactable);
            transform.SetLocalPositionAndRotation(_startPosition, _startRotation);
            if (TryGetComponent(out Rigidbody body) && !body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
    }
}
