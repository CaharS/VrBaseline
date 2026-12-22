using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;

namespace VrBaseline.Experiences
{
    // The player can teleport onto everything in an experience that stands still and faces up.
    static class TeleportSurfaces
    {
        const string Layer = "Teleport";
        const float MaxSlope = 40f;

        public static void Add(Transform root)
        {
            var target = new GameObject("Teleport Surfaces");
            // Colliders are registered when the area wakes up.
            target.SetActive(false);
            target.transform.SetParent(root, false);
            var area = target.AddComponent<TeleportationArea>();
            area.interactionLayers = InteractionLayerMask.GetMask(Layer);
            area.selectMode = InteractableSelectMode.Multiple;
            area.filterSelectionByHitNormal = true;
            area.upNormalToleranceDegrees = MaxSlope;
            // Hands touching a wall would otherwise measure the distance to every collider in the experience.
            area.getDistanceOverride = (_, position) => new DistanceInfo { point = position, distanceSqr = float.MaxValue };
            Collect(root, area.colliders);
            target.SetActive(true);
        }

        static void Collect(Transform root, List<Collider> surfaces)
        {
            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (!collider.isTrigger
                    && collider.GetComponentInParent<Rigidbody>(true) == null
                    && collider.GetComponentInParent<XRBaseInteractable>(true) == null)
                    surfaces.Add(collider);
            }
        }
    }
}
