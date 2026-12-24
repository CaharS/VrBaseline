using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using VrBaseline.Behaviours.Objects;

namespace VrBaseline.Experiences
{
    // The player can teleport onto everything in an experience that faces up and stands still, or turns and slides like
    // the floor of a crane.
    sealed class TeleportSurfaces
    {
        const string Layer = "Teleport";
        const float MaxSlope = 40f;

        readonly Transform _root;
        readonly TeleportationArea _area;

        public TeleportSurfaces(Transform root)
        {
            _root = root;
            var target = new GameObject("Teleport Surfaces");
            target.SetActive(false);
            target.transform.SetParent(root, false);
            _area = target.AddComponent<TeleportationArea>();
            _area.interactionLayers = InteractionLayerMask.GetMask(Layer);
            _area.selectMode = InteractableSelectMode.Multiple;
            _area.filterSelectionByHitNormal = true;
            _area.upNormalToleranceDegrees = MaxSlope;
            // Hands touching a wall would otherwise measure the distance to every collider in the experience.
            _area.getDistanceOverride = (_, position) => new DistanceInfo { point = position, distanceSqr = float.MaxValue };
            Refresh();
        }

        // Call after objects were built or removed. Colliders are registered when the area wakes up.
        public void Refresh()
        {
            _area.gameObject.SetActive(false);
            List<Collider> surfaces = _area.colliders;
            surfaces.Clear();
            foreach (Collider collider in _root.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.isTrigger
                    && StandsStill(collider.GetComponentInParent<Rigidbody>(true))
                    && collider.GetComponentInParent<XRBaseInteractable>(true) == null)
                    surfaces.Add(collider);
            }
            _area.gameObject.SetActive(true);
        }

        static bool StandsStill(Rigidbody body) => body == null || body.TryGetComponent(out Mover _);
    }
}
