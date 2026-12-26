using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences.Rules
{
    // What can be asked of any object, whatever it does. Written like a port, and only read when a condition is checked.
    public static class ObjectState
    {
        public const string Visible = "object.visible";
        public const string InHand = "object.held";
        public const string Resting = "object.resting";

        const float SlowSpeed = 0.05f;

        public static readonly IReadOnlyList<PortInfo> All = new[]
        {
            new PortInfo(Visible, "is there", false, false, false, true),
            new PortInfo(InHand, "is in a hand", false, false, false, true),
            new PortInfo(Resting, "lies still", false, false, false, true),
        };

        public static bool Is(string port) => port == Visible || port == InHand || port == Resting;

        public static float Read(string port, GameObject target)
        {
            if (target == null || !target.activeInHierarchy)
                return 0f;
            switch (port)
            {
                case InHand:
                    return target.TryGetComponent(out XRBaseInteractable interactable) && interactable.isSelected ? 1f : 0f;
                case Resting:
                    var body = target.GetComponentInParent<Rigidbody>();
                    return body == null || body.IsSleeping() || body.linearVelocity.sqrMagnitude < SlowSpeed * SlowSpeed ? 1f : 0f;
                default:
                    return 1f;
            }
        }
    }
}
