using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VrBaseline.Behaviours.Objects
{
    // For whatever takes an object away from where it is, also out of a hand.
    public static class ObjectPlacing
    {
        public static void LetGo(GameObject target)
        {
            if (target.TryGetComponent(out XRBaseInteractable interactable) && interactable.isSelected)
                interactable.interactionManager.CancelInteractableSelection((IXRSelectInteractable)interactable);
        }

        public static void Put(GameObject target, Vector3 position, Quaternion rotation)
        {
            LetGo(target);
            target.transform.SetPositionAndRotation(position, rotation);
            Stop(target);
        }

        public static void Stop(GameObject target)
        {
            if (!target.TryGetComponent(out Rigidbody body) || body.isKinematic)
                return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }
}
