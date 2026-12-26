using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

namespace VrBaseline.Core
{
    public class Respawner : MonoBehaviour
    {
        [SerializeField] XROrigin _origin;
        [SerializeField] ScreenFader _fader;
        [SerializeField] GravityProvider _gravity;
        [Tooltip("Optional. When empty, the rig's starting pose is the spawn point.")]
        [SerializeField] Transform _spawnPoint;
        [SerializeField] float _fallResetHeight = -20f;
        [SerializeField] float _fadeOutTime = 0.15f;
        [SerializeField] float _fadeInTime = 0.3f;
        [SerializeField] InputAction _resetAction = new InputAction("Reset", InputActionType.Button,
            "<XRController>{LeftHand}/{SecondaryButton}", "hold(duration=1)");

        Transform _originTransform;
        Transform _camera;
        Vector3 _startPosition;
        Vector3 _startForward;
        WaitForSecondsRealtime _fadeOutWait;
        Coroutine _routine;

        public event Action Respawned;

        // Off while the player may be anywhere, also far below the ground.
        public bool WatchesHeight { get; set; } = true;

        public Transform SpawnPoint
        {
            get => _spawnPoint;
            set => _spawnPoint = value;
        }

        public float FallResetHeight
        {
            get => _fallResetHeight;
            set => _fallResetHeight = value;
        }

        void Awake()
        {
            _originTransform = _origin.transform;
            _camera = _origin.Camera.transform;
            _startPosition = _originTransform.position;
            _startForward = _originTransform.forward;
            _fadeOutWait = new WaitForSecondsRealtime(_fadeOutTime);
        }

        void OnEnable()
        {
            _resetAction.performed += OnResetPerformed;
            _resetAction.Enable();
        }

        void OnDisable()
        {
            _resetAction.performed -= OnResetPerformed;
            _resetAction.Disable();
            if (_routine != null)
            {
                StopCoroutine(_routine);
                _routine = null;
                if (_fader != null)
                    _fader.SetAlpha(0f);
            }
        }

        void Update()
        {
            if (WatchesHeight && _routine == null && _camera.position.y < _fallResetHeight)
                Respawn();
        }

        public void Respawn()
        {
            if (_routine == null)
                _routine = StartCoroutine(RespawnRoutine(null, default));
        }

        // Somewhere else than where the experience starts, with the same short darkness.
        public void Bring(Vector3 position, Vector3 forward)
        {
            if (_routine == null)
                _routine = StartCoroutine(RespawnRoutine(position, forward));
        }

        // At once and without a fade, for whoever already has the screen dark.
        public void PlaceAtSpawn()
        {
            MoveToSpawn();
            Respawned?.Invoke();
        }

        void OnResetPerformed(InputAction.CallbackContext context)
        {
            Debug.Log("Respawn requested by " + context.control.path);
            Respawn();
        }

        IEnumerator RespawnRoutine(Vector3? position, Vector3 forward)
        {
            if (_fader != null)
            {
                _fader.FadeTo(1f, _fadeOutTime);
                yield return _fadeOutWait;
            }

            if (position.HasValue)
            {
                MoveTo(position.Value, forward);
                Respawned?.Invoke();
            }
            else
            {
                PlaceAtSpawn();
            }

            if (_fader != null)
                _fader.FadeTo(0f, _fadeInTime);
            _routine = null;
        }

        void MoveToSpawn()
        {
            Vector3 position = _spawnPoint != null ? _spawnPoint.position : _startPosition;
            Vector3 forward = _spawnPoint != null ? _spawnPoint.forward : _startForward;
            MoveTo(position, forward);
        }

        void MoveTo(Vector3 position, Vector3 forward)
        {
            // An editor looking down on the experience as a giant starts at life size again.
            _originTransform.localScale = Vector3.one;
            _origin.MatchOriginUpCameraForward(Vector3.up, forward);
            Vector3 head = _camera.position;
            _originTransform.position += new Vector3(
                position.x - head.x,
                position.y - _originTransform.position.y,
                position.z - head.z);
            Physics.SyncTransforms();

            if (_gravity != null)
                _gravity.ResetFallForce();
        }
    }
}
