using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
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
        [SerializeField] float _maxSpeed = 20f;

        HandMode _mode = HandMode.SolidWhileGrip;
        Collider[] _colliders;
        Transform _bodyTransform;
        Vector3 _visualLocalPosition;
        Quaternion _visualLocalRotation;
        bool _wantsSolid;
        bool _solid = true;
        bool _visualDetached;

        public HandMode Mode => _mode;
        public bool IsSolid => _solid;

        public void SetMode(HandMode mode) => _mode = mode;

        void Awake()
        {
            _bodyTransform = _body.transform;
            _colliders = _body.GetComponentsInChildren<Collider>(true);
            _visualLocalPosition = _visual.localPosition;
            _visualLocalRotation = _visual.localRotation;

            // A rigidbody under a moving rig gets dragged by its parent; it must live at the scene root.
            _bodyTransform.SetParent(null, true);
            _body.maxAngularVelocity = 50f;

            for (int i = 0; i < _colliders.Length; i++)
                Physics.IgnoreCollision(_colliders[i], _playerBody);

            SetSolid(false);
        }

        void OnEnable()
        {
            _interactor.selectEntered.AddListener(OnSelectEntered);
            _interactor.selectExited.AddListener(OnSelectExited);
        }

        void OnDisable()
        {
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

        // Decided after XRInteractionManager's update, so a grip press that grabs never turns the hand solid.
        void Update()
        {
            _wantsSolid = _mode switch
            {
                HandMode.AlwaysSolid => true,
                HandMode.SolidWhileGrip => _grip.action.IsPressed() && !_interactor.hasSelection,
                _ => false,
            };
        }

        void FixedUpdate()
        {
            if (_wantsSolid != _solid)
                SetSolid(_wantsSolid);
            if (!_solid)
                return;

            Vector3 toTarget = _target.position - _body.position;
            if (toTarget.sqrMagnitude > _snapDistance * _snapDistance)
            {
                Snap();
                return;
            }

            float step = Time.fixedDeltaTime;
            _body.linearVelocity = Vector3.ClampMagnitude(toTarget / step, _maxSpeed);

            Quaternion delta = _target.rotation * Quaternion.Inverse(_body.rotation);
            delta.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180f)
                angle -= 360f;
            _body.angularVelocity = Mathf.Abs(angle) > 0.01f && !float.IsInfinity(axis.x)
                ? axis * (angle * Mathf.Deg2Rad / step)
                : Vector3.zero;
        }

        void LateUpdate()
        {
            bool blocked = _solid &&
                (_bodyTransform.position - _target.position).sqrMagnitude > _blockedDistance * _blockedDistance;
            if (blocked)
            {
                Quaternion rotation = _bodyTransform.rotation;
                _visual.SetPositionAndRotation(
                    _bodyTransform.position + rotation * _visualLocalPosition,
                    rotation * _visualLocalRotation);
                _visualDetached = true;
            }
            else if (_visualDetached)
            {
                AttachVisual();
            }
        }

        void SetSolid(bool solid)
        {
            _solid = solid;
            if (solid)
                Snap();
            _body.isKinematic = !solid;
            for (int i = 0; i < _colliders.Length; i++)
                _colliders[i].enabled = solid;
            if (_controllerVisual != null)
                _controllerVisual.SetSolid(solid);
        }

        void Snap()
        {
            _body.position = _target.position;
            _body.rotation = _target.rotation;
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
        void OnSelectEntered(SelectEnterEventArgs args) => SetIgnore(args.interactableObject, true);

        void OnSelectExited(SelectExitEventArgs args) => SetIgnore(args.interactableObject, false);

        void SetIgnore(UnityEngine.XR.Interaction.Toolkit.Interactables.IXRInteractable interactable, bool ignore)
        {
            var colliders = interactable.colliders;
            for (int c = 0; c < colliders.Count; c++)
            {
                Collider other = colliders[c];
                if (other == null)
                    continue;
                Physics.IgnoreCollision(other, _playerBody, ignore);
                for (int i = 0; i < _colliders.Length; i++)
                    Physics.IgnoreCollision(other, _colliders[i], ignore);
            }
        }
    }
}
