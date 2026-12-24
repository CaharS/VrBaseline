using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace VrBaseline.Player
{
    // A rigidbody that follows the controller by velocity, so a solid hand stops at walls and pushes objects.
    public class PhysicsHand : MonoBehaviour
    {
        [SerializeField] Transform _target;
        [SerializeField] Rigidbody _body;
        [SerializeField] Transform _visual;
        [SerializeField] ControllerVisual _controllerVisual;
        [SerializeField] NearFarInteractor _interactor;
        [SerializeField] InputActionReference _grip;
        [SerializeField] CharacterController _playerBody;
        [SerializeField] float _snapDistance = 0.5f;
        [SerializeField] float _blockedDistance = 0.02f;
        [SerializeField] float _visualBlendTime = 0.08f;
        [SerializeField] float _maxSpeed = 20f;

        static readonly List<PhysicsHand> s_All = new List<PhysicsHand>(2);

        readonly List<Released> _released = new List<Released>(4);
        readonly List<Collider> _ignored = new List<Collider>(2);
        HandMode _mode = HandMode.SolidWhileGrip;
        Collider[] _colliders;
        Transform _bodyTransform;
        Transform _visualParent;
        Vector3 _visualLocalPosition;
        Quaternion _visualLocalRotation;
        Vector3 _commandedPosition;
        bool _wantsSolid;
        bool _solid = true;
        bool _blocked;
        float _visualBlend;
        bool _visualDetached;
        // Null when it is empty, or holds on to something that stays where it is.
        Rigidbody _heldBody;

        public static IReadOnlyList<PhysicsHand> All => s_All;

        // Where the controller is, also when the hand is a ghost and has no colliders.
        public Vector3 TargetPosition => _target.position;
        public HandMode Mode => _mode;
        public bool IsSolid => _solid;

        // Where the hand is seen: with the controller, or outside the wall that holds it back.
        public void GetShownPose(out Vector3 position, out Quaternion rotation)
        {
            rotation = _visual.rotation * Quaternion.Inverse(_visualLocalRotation);
            position = _visual.position - rotation * _visualLocalPosition;
        }

        public void SetMode(HandMode mode) => _mode = mode;

        public void SetShown(bool shown) => _visual.gameObject.SetActive(shown);

        // Other body parts of the player (head) that this hand never hits. The caller must pass an enabled collider.
        public void AddIgnoredCollider(Collider other)
        {
            if (!_ignored.Contains(other))
                _ignored.Add(other);
            if (_solid && _colliders != null)
                SetIgnoredPair(other, true);
        }

        public void RemoveIgnoredCollider(Collider other) => _ignored.Remove(other);

        // What the player stands on has moved them: turned around the origin of the world, then moved. The hand and what it
        // holds would otherwise trail behind.
        public void Carry(Pose step)
        {
            _commandedPosition = step.position + step.rotation * _commandedPosition;
            Carry(_body, step);
            if (_heldBody != null && !_heldBody.isKinematic)
                Carry(_heldBody, step);
        }

        static void Carry(Rigidbody body, Pose step)
        {
            Vector3 position = step.position + step.rotation * body.position;
            Quaternion rotation = step.rotation * body.rotation;
            body.position = position;
            body.rotation = rotation;
            body.transform.SetPositionAndRotation(position, rotation);
        }

        void Awake()
        {
            _bodyTransform = _body.transform;
            _colliders = _body.GetComponentsInChildren<Collider>(true);
            _visualParent = _visual.parent;
            _visualLocalPosition = _visual.localPosition;
            _visualLocalRotation = _visual.localRotation;

            // A rigidbody under a moving rig gets dragged by its parent; it must live at the scene root.
            _bodyTransform.SetParent(null, true);
            _body.maxAngularVelocity = 50f;

            SetSolid(false);
        }

        void OnEnable()
        {
            s_All.Add(this);
            _interactor.selectEntered.AddListener(OnSelectEntered);
            _interactor.selectExited.AddListener(OnSelectExited);
        }

        void OnDisable()
        {
            s_All.Remove(this);
            _interactor.selectEntered.RemoveListener(OnSelectEntered);
            _interactor.selectExited.RemoveListener(OnSelectExited);
            _wantsSolid = false;
            if (_body != null)
                SetSolid(false);
            AttachVisual();
        }

        void OnDestroy()
        {
            if (_body != null)
                Destroy(_body.gameObject);
        }

        void Update()
        {
            _wantsSolid = _mode switch
            {
                HandMode.AlwaysSolid => true,
                HandMode.SolidWhileGrip => _grip.action.IsPressed() || _interactor.hasSelection,
                _ => false,
            };
        }

        void FixedUpdate()
        {
            if (_wantsSolid != _solid)
                SetSolid(_wantsSolid);
            RestoreReleased();
            if (!_solid)
                return;

            Vector3 bodyPosition = _body.position;
            Vector3 toTarget = _target.position - bodyPosition;
            if (toTarget.sqrMagnitude > _snapDistance * _snapDistance)
            {
                Snap();
                return;
            }

            // Blocked = the last step did not reach where it was sent. Comparing with the controller
            // instead would count locomotion and interpolation lag as blocking and make the visual flicker.
            float missed = (bodyPosition - _commandedPosition).sqrMagnitude;
            float release = _blockedDistance * 0.5f;
            if (missed > _blockedDistance * _blockedDistance)
                _blocked = true;
            else if (missed < release * release)
                _blocked = false;

            float step = Time.fixedDeltaTime;
            Vector3 velocity = Vector3.ClampMagnitude(toTarget / step, _maxSpeed);
            _body.linearVelocity = velocity;
            _commandedPosition = bodyPosition + velocity * step;

            Quaternion delta = _target.rotation * Quaternion.Inverse(_body.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f)
                angle -= 360f;
            _body.angularVelocity = Mathf.Abs(angle) > 0.01f && !float.IsInfinity(axis.x)
                ? axis * (angle * Mathf.Deg2Rad / step)
                : Vector3.zero;
        }

        // Blocked: the visual shows the body, which stays outside walls. Blending hides the step between
        // the controller and the body, which trails it by up to two physics steps while moving.
        void LateUpdate()
        {
            float goal = _solid && _blocked ? 1f : 0f;
            _visualBlend = Mathf.MoveTowards(_visualBlend, goal, Time.deltaTime / _visualBlendTime);
            if (_visualBlend <= 0f)
            {
                if (_visualDetached)
                    AttachVisual();
                return;
            }

            Quaternion bodyRotation = _bodyTransform.rotation;
            Vector3 position = _bodyTransform.position + bodyRotation * _visualLocalPosition;
            Quaternion rotation = bodyRotation * _visualLocalRotation;
            if (_visualBlend < 1f)
            {
                position = Vector3.Lerp(_visualParent.TransformPoint(_visualLocalPosition), position, _visualBlend);
                rotation = Quaternion.Slerp(_visualParent.rotation * _visualLocalRotation, rotation, _visualBlend);
            }
            _visual.SetPositionAndRotation(position, rotation);
            _visualDetached = true;
        }

        void SetSolid(bool solid)
        {
            _solid = solid;
            if (solid)
                Snap();
            else
            {
                _blocked = false;
                _visualBlend = 0f;
            }
            _body.isKinematic = !solid;
            for (int i = 0; i < _colliders.Length; i++)
            {
                _colliders[i].enabled = solid;
                // Re-applied on every enable: toggling a collider can drop its ignore pairs.
                if (solid)
                    Physics.IgnoreCollision(_colliders[i], _playerBody);
            }
            if (solid)
            {
                for (int i = 0; i < _ignored.Count; i++)
                {
                    if (_ignored[i] != null && _ignored[i].enabled && _ignored[i].gameObject.activeInHierarchy)
                        SetIgnoredPair(_ignored[i], true);
                }
            }
            if (solid)
            {
                var held = _interactor.interactablesSelected;
                for (int h = 0; h < held.Count; h++)
                    SetIgnore(held[h], true);
                for (int r = 0; r < _released.Count; r++)
                {
                    Released entry = _released[r];
                    if (entry.interactable as Object == null)
                        continue;
                    if (!entry.handRestored)
                        SetHandIgnore(entry.colliders, true);
                    if (!entry.bodyRestored)
                        SetBodyIgnore(entry.colliders, true);
                }
            }
            if (_controllerVisual != null)
                _controllerVisual.SetSolid(solid);
        }

        void Snap()
        {
            _body.position = _target.position;
            _body.rotation = _target.rotation;
            _commandedPosition = _target.position;
            _blocked = false;
            _bodyTransform.SetPositionAndRotation(_target.position, _target.rotation);
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }
        }

        void AttachVisual()
        {
            _visual.localPosition = _visualLocalPosition;
            _visual.localRotation = _visualLocalRotation;
            _visualDetached = false;
        }

        // Held objects must not collide with the hand holding them or with the player's own body.
        void OnSelectEntered(SelectEnterEventArgs args)
        {
            int index = IndexOfReleased(args.interactableObject);
            if (index >= 0)
                _released.RemoveAt(index);
            SetIgnore(args.interactableObject, true);
            args.interactableObject.transform.TryGetComponent(out _heldBody);
        }

        // Collision comes back only once the released object is clear of the hand (and, separately, the body),
        // otherwise depenetration would kick it away.
        void OnSelectExited(SelectExitEventArgs args)
        {
            _heldBody = null;
            if (IndexOfReleased(args.interactableObject) < 0)
                {
                _released.Add(new Released
                {
                    interactable = args.interactableObject,
                    device = args.interactableObject.transform.GetComponentInParent<XRGrabInteractable>(),
                    colliders = CollidersOf(args.interactableObject),
                });
            }
        }

        int IndexOfReleased(IXRInteractable interactable)
        {
            for (int i = 0; i < _released.Count; i++)
            {
                if (_released[i].interactable == interactable)
                    return i;
            }
            return -1;
        }

        void RestoreReleased()
        {
            for (int r = _released.Count - 1; r >= 0; r--)
            {
                Released entry = _released[r];
                if (entry.interactable as Object == null)
                {
                    _released.RemoveAt(r);
                    continue;
                }

                List<Collider> colliders = entry.colliders;
                if (!entry.handRestored && !OverlapsHand(colliders))
                {
                    SetHandIgnore(colliders, false);
                    entry.handRestored = true;
                }
                // It or the device it is part of is still held (other hand, socket on the rig): whoever holds it
                // keeps the body ignore.
                if (!entry.bodyRestored && !IsSelected(entry.interactable) && !(entry.device != null && entry.device.isSelected) && !OverlapsBody(colliders))
                {
                    SetBodyIgnore(colliders, false);
                    entry.bodyRestored = true;
                }

                if (entry.handRestored && entry.bodyRestored)
                    _released.RemoveAt(r);
                else
                    _released[r] = entry;
            }
        }

        static bool IsSelected(IXRInteractable interactable) =>
            interactable is IXRSelectInteractable selectable && selectable.isSelected;

        bool OverlapsHand(List<Collider> colliders)
        {
            for (int c = 0; c < colliders.Count; c++)
            {
                Collider other = colliders[c];
                if (other == null || !other.enabled)
                    continue;
                Bounds bounds = other.bounds;
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i].enabled && bounds.Intersects(_colliders[i].bounds))
                        return true;
                }
            }
            return false;
        }

        bool OverlapsBody(List<Collider> colliders)
        {
            Bounds body = _playerBody.bounds;
            for (int c = 0; c < colliders.Count; c++)
            {
                Collider other = colliders[c];
                if (other != null && other.enabled && other.bounds.Intersects(body))
                    return true;
            }
            return false;
        }

        void SetIgnoredPair(Collider other, bool ignore)
        {
            for (int i = 0; i < _colliders.Length; i++)
                Physics.IgnoreCollision(other, _colliders[i], ignore);
        }

        void SetIgnore(IXRInteractable interactable, bool ignore)
        {
            List<Collider> colliders = CollidersOf(interactable);
            SetHandIgnore(colliders, ignore);
            SetBodyIgnore(colliders, ignore);
        }

        // A bow's string is an interactable of its own but moves with the bow, so it counts as held too.
        static List<Collider> CollidersOf(IXRInteractable interactable)
        {
            if (!interactable.transform.TryGetComponent(out Rigidbody body))
                return interactable.colliders;
            var colliders = new List<Collider>();
            body.GetComponentsInChildren(colliders);
            for (int i = colliders.Count - 1; i >= 0; i--)
            {
                if (colliders[i].attachedRigidbody != body)
                    colliders.RemoveAt(i);
            }
            return colliders;
        }

        void SetHandIgnore(List<Collider> colliders, bool ignore)
        {
            for (int c = 0; c < colliders.Count; c++)
            {
                Collider other = colliders[c];
                if (other == null)
                    continue;
                for (int i = 0; i < _colliders.Length; i++)
                    Physics.IgnoreCollision(other, _colliders[i], ignore);
            }
        }

        void SetBodyIgnore(List<Collider> colliders, bool ignore)
        {
            for (int c = 0; c < colliders.Count; c++)
            {
                if (colliders[c] != null)
                    Physics.IgnoreCollision(colliders[c], _playerBody, ignore);
            }
        }

        struct Released
        {
            public IXRInteractable interactable;
            public XRGrabInteractable device;
            public List<Collider> colliders;
            public bool handRestored;
            public bool bodyRestored;
        }
    }
}
