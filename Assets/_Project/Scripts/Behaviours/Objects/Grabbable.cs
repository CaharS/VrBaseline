using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VrBaseline.Behaviours.Objects
{
    // Physical: collides while held (velocity tracking). Kinematic: cheap, passes through while held.
    [RequireComponent(typeof(Rigidbody), typeof(XRGrabInteractable))]
    public class Grabbable : MonoBehaviour
    {
        static readonly List<Grabbable> s_All = new List<Grabbable>();

        [SerializeField] GrabStyle _style = GrabStyle.Physical;
        [Tooltip("Optional fixed grip, e.g. a handle. When empty the object is held where it was grabbed.")]
        [SerializeField] Transform _gripPoint;
        [SerializeField] bool _throwable = true;
        [Tooltip("Continuous collision for fast objects such as balls.")]
        [SerializeField] bool _fast;
        [SerializeField] float _throwSmoothing = 0.25f;

        Rigidbody _body;
        XRGrabInteractable _grab;
        bool _simulate = true;

        public static IReadOnlyList<Grabbable> All => s_All;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _grab = GetComponent<XRGrabInteractable>();
            Configure();
        }

        void OnEnable() => s_All.Add(this);

        void OnDisable() => s_All.Remove(this);

        public void SetPhysics(bool simulate, bool gravity)
        {
            _simulate = simulate;
            _body.useGravity = gravity;
            if (!_grab.isSelected)
                _body.isKinematic = !simulate;
            _grab.throwOnDetach = simulate && _throwable;
        }

        void Configure()
        {
            _grab.movementType = _style == GrabStyle.Physical
                ? XRBaseInteractable.MovementType.VelocityTracking
                : XRBaseInteractable.MovementType.Instantaneous;
            _grab.useDynamicAttach = _gripPoint == null;
            if (_gripPoint != null)
                _grab.attachTransform = _gripPoint;
            _grab.throwOnDetach = _simulate && _throwable;
            _grab.throwSmoothingDuration = _throwSmoothing;

            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = _fast
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.Discrete;
        }
    }
}
