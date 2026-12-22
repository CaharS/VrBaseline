using UnityEngine;
using UnityEngine.InputSystem;

namespace VrBaseline.Player
{
    public class TeleportRayToggle : MonoBehaviour
    {
        [SerializeField] InputActionReference _teleportMode;
        [SerializeField] GameObject _ray;

        bool _allowed = true;
        bool _deactivatePending;

        public bool IsAiming => _ray.activeSelf;

        public void SetAllowed(bool allowed)
        {
            _allowed = allowed;
            if (!allowed)
            {
                _deactivatePending = false;
                _ray.SetActive(false);
            }
        }

        void OnEnable()
        {
            _ray.SetActive(false);
            InputAction action = _teleportMode.action;
            action.started += OnTeleportStarted;
            action.canceled += OnTeleportCanceled;
        }

        void OnDisable()
        {
            InputAction action = _teleportMode.action;
            action.started -= OnTeleportStarted;
            action.canceled -= OnTeleportCanceled;
            _deactivatePending = false;
            _ray.SetActive(false);
        }

        // Runs after XRInteractionManager, so the ray has already finished its teleport this frame.
        void Update()
        {
            if (!_deactivatePending)
                return;
            _deactivatePending = false;
            _ray.SetActive(false);
        }

        void OnTeleportStarted(InputAction.CallbackContext context)
        {
            if (!_allowed)
                return;
            _deactivatePending = false;
            _ray.SetActive(true);
        }

        void OnTeleportCanceled(InputAction.CallbackContext context) => _deactivatePending = true;
    }
}
