using System;
using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Getting around while editing: walking as in the game, flying, or standing over the experience like over
    // a model. Enabled only while editing.
    public class EditNavigation : MonoBehaviour
    {
        const int GroundLayers = 1;
        const float FadeOut = 0.1f;
        const float FadeIn = 0.15f;

        struct Hold
        {
            public Transform Hand;
            public Vector3 Point;
        }

        [SerializeField] ExperienceSession _session;
        [SerializeField] PlayerRig _rig;
        [SerializeField] XROrigin _origin;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;
        [SerializeField] EnvironmentView _environment;
        [SerializeField] InputAction _nextAction = new InputAction("Next Travel Mode", InputActionType.Button,
            "<XRController>{RightHand}/{PrimaryButton}");

        readonly List<Hold> _holds = new List<Hold>(2);
        Transform _originTransform;
        Transform _head;
        Coroutine _change;

        // Before the change, so nothing held by the tools jumps along.
        public event Action Changing;
        public event Action Changed;

        public TravelMode Mode { get; private set; } = TravelMode.Walk;
        // How many times larger than life the player is.
        public float ViewScale => _originTransform.localScale.x;
        public bool CanHoldSpace => Mode == TravelMode.Miniature && _change == null;

        void Awake()
        {
            _originTransform = _origin.transform;
            _head = _origin.Camera.transform;
        }

        void OnEnable()
        {
            _nextAction.performed += OnNext;
            _nextAction.Enable();
            _respawner.Respawned += OnRespawned;
            // Falling or lying in the dark is part of the game that has just stopped.
            if (_rig.IsFalling || _rig.IsDown)
                _respawner.PlaceAtSpawn();
            Apply(TravelMode.Walk);
        }

        void OnDisable()
        {
            _nextAction.performed -= OnNext;
            _nextAction.Disable();
            // The scene is going away, with the rig first.
            if (_originTransform == null || _respawner == null)
                return;
            _respawner.Respawned -= OnRespawned;
            if (_change != null)
            {
                StopCoroutine(_change);
                _change = null;
                if (_fader != null)
                    _fader.FadeTo(0f, FadeIn);
            }
            _holds.Clear();
            if (_originTransform.localScale.x != 1f)
                Land();
            Apply(TravelMode.Walk);
            _rig.SetTravel(TravelMode.Play);
        }

        void Update()
        {
            if (_holds.Count == 0)
                return;
            Hold first = _holds[0];
            if (_holds.Count == 1)
            {
                _originTransform.position += first.Point - first.Hand.position;
            }
            else
            {
                Hold second = _holds[1];
                float scale = ViewScale;
                Pose rig = ModelView.Hold(new Pose(_originTransform.position, _originTransform.rotation),
                    first.Hand.position, second.Hand.position, first.Point, second.Point, ref scale);
                _originTransform.localScale = Vector3.one * scale;
                _originTransform.SetPositionAndRotation(rig.position, rig.rotation);
            }
            Physics.SyncTransforms();
        }

        // Takes hold of the space around the model: one hand pulls it along, two also turn and resize it.
        public void HoldSpace(Transform hand)
        {
            _holds.Add(default);
            HoldAnew(hand);
        }

        public void ReleaseSpace(Transform hand)
        {
            int index = _holds.FindIndex(hold => hold.Hand == hand);
            if (index < 0)
                return;
            _holds.RemoveAt(index);
            if (_holds.Count > 0)
                HoldAnew(_holds[0].Hand);
        }

        // At the size limits the hands slip off the points they held.
        void HoldAnew(Transform newest)
        {
            for (int i = 0; i < _holds.Count; i++)
            {
                Transform hand = _holds[i].Hand != null ? _holds[i].Hand : newest;
                _holds[i] = new Hold { Hand = hand, Point = hand.position };
            }
        }

        public void SetMode(TravelMode mode)
        {
            if (mode == Mode || _change != null || !isActiveAndEnabled)
                return;
            Changing?.Invoke();
            _holds.Clear();
            // Nothing moves when lifting off.
            if (Mode == TravelMode.Walk && mode == TravelMode.Fly)
                Apply(mode);
            else
                _change = StartCoroutine(Change(mode));
        }

        IEnumerator Change(TravelMode mode)
        {
            _fader.FadeTo(1f, FadeOut);
            yield return new WaitForSecondsRealtime(FadeOut);
            if (mode == TravelMode.Miniature)
                Rise();
            else if (Mode == TravelMode.Miniature)
                Land();
            Apply(mode);
            if (mode == TravelMode.Walk)
                StandOnGround();
            _fader.FadeTo(0f, FadeIn);
            _change = null;
        }

        void Apply(TravelMode mode)
        {
            Mode = mode;
            _rig.SetTravel(mode);
            _respawner.WatchesHeight = mode == TravelMode.Walk;
            _environment.FogVisible = mode != TravelMode.Miniature;
            Changed?.Invoke();
        }

        void Rise()
        {
            Vector3 focus = _head.position;
            focus.y = TryFindGround(_head.position, out float ground) ? ground : _originTransform.position.y;
            Vector3 head = _originTransform.InverseTransformPoint(_head.position);
            _originTransform.localScale = Vector3.one * ModelView.StartScale;
            _originTransform.position = ModelView.RigPosition(focus, _originTransform.rotation, head, _head.forward, ModelView.StartScale);
            Physics.SyncTransforms();
        }

        // Back to life size, at the place in the model the player was looking down on.
        void Land()
        {
            Vector3 focus = ModelView.Focus(_head.position, _head.forward, ViewScale);
            var above = new Vector3(focus.x, _head.position.y, focus.z);
            if (TryFindGround(above, out float ground))
                focus.y = ground;
            Vector3 head = _originTransform.InverseTransformPoint(_head.position);
            head.y = 0f;
            _originTransform.localScale = Vector3.one;
            _originTransform.position = focus - _originTransform.rotation * head;
            Physics.SyncTransforms();
        }

        void StandOnGround()
        {
            if (!TryFindGround(_head.position, out float ground))
            {
                _respawner.PlaceAtSpawn();
                return;
            }
            Vector3 position = _originTransform.position;
            position.y = ground;
            _originTransform.position = position;
            Physics.SyncTransforms();
        }

        static bool TryFindGround(Vector3 from, out float height)
        {
            bool found = Physics.Raycast(from, Vector3.down, out RaycastHit hit, Mathf.Infinity, GroundLayers, QueryTriggerInteraction.Ignore);
            height = hit.point.y;
            return found;
        }

        // The start is always at life size; whoever was looking at the model goes on doing so, from above the start.
        void OnRespawned()
        {
            _holds.Clear();
            if (_session.Editing && Mode == TravelMode.Miniature)
                Rise();
        }

        void OnNext(InputAction.CallbackContext context) =>
            SetMode(Mode == TravelMode.Miniature ? TravelMode.Walk : Mode + 1);
    }
}
