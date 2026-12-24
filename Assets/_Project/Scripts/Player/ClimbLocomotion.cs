using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;

namespace VrBaseline.Player
{
    // Moves the player so that the gripping hand stays on its hold, and turns them with both hands. Unlike XRI's
    // ClimbProvider the hold may move (a handle inside a vehicle) and hands can tire. Letting go never throws
    // the player.
    [DefaultExecutionOrder(XRInteractionUpdateOrder.k_LocomotionProviders)]
    public class ClimbLocomotion : LocomotionProvider, IGravityController
    {
        const float WarnStrength = 0.4f;
        const float RegrabStrength = 0.3f;

        [Serializable]
        struct Hand
        {
            public XRBaseInteractor interactor;
            public HapticImpulsePlayer haptics;
            public ControllerVisual visual;
        }

        struct Grip
        {
            public IXRSelectInteractor Interactor;
            public IXRSelectInteractable Hold;
            public Transform Frame;
            public Vector3 Anchor;
        }

        // Turns around the body and brings the hand back to its hold in one go: a frame in between would shake
        // the view.
        sealed class HoldMovement : XROriginMovement
        {
            public Transform Hand;
            public Vector3 Hold;
            public float Turn;

            public override void Apply(XRMovableBody body)
            {
                if (Turn != 0f)
                    body.originTransform.RotateAround(body.GetBodyGroundWorldPosition(), Vector3.up, Turn);
                motion = Hold - Hand.position;
                base.Apply(body);
            }
        }

        [SerializeField] PlayerRig _rig;
        [SerializeField] GravityProvider _gravity;
        [Tooltip("The left one, then the right one.")]
        [SerializeField] Hand[] _hands = Array.Empty<Hand>();

        readonly List<Grip> _grips = new List<Grip>(2);
        readonly HoldMovement _movement = new HoldMovement();
        Transform _origin;
        ClimbTurn _turn;
        float[] _strength;
        bool[] _exhausted;
        float[] _nextPulse;
        IXRSelectInteractable[] _carried;
        float[] _carriedKg;

        public bool IsClimbing => _grips.Count > 0;
        // What carries the player right now; null when they hold on to nothing.
        public Transform Hold => _grips.Count > 0 ? _grips[_grips.Count - 1].Frame : null;

        bool IGravityController.canProcess => isActiveAndEnabled;
        bool IGravityController.gravityPaused => false;

        protected override void Awake()
        {
            base.Awake();
            _origin = GetComponentInParent<XROrigin>().transform;
            _strength = new float[_hands.Length];
            _exhausted = new bool[_hands.Length];
            _nextPulse = new float[_hands.Length];
            _carried = new IXRSelectInteractable[_hands.Length];
            _carriedKg = new float[_hands.Length];
            Array.Fill(_strength, 1f);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (_grips.Count == 0)
                return;
            _grips.Clear();
            Finish();
        }

        public float StrengthOf(int hand) => _strength[hand];

        public bool CanGrip(IXRSelectInteractor interactor)
        {
            if (!isActiveAndEnabled || _rig.Settings == null || !_rig.Settings.climb)
                return false;
            int hand = IndexOf(interactor);
            return hand >= 0 && !_exhausted[hand];
        }

        public void Begin(IXRSelectInteractor interactor, IXRSelectInteractable hold, Transform frame)
        {
            _grips.Add(new Grip
            {
                Interactor = interactor,
                Hold = hold,
                Frame = frame,
                Anchor = frame.InverseTransformPoint(interactor.transform.position),
            });
            _turn.Reset();
            TellRig();
            if (_grips.Count > 1)
                return;
            TryPrepareLocomotion();
            _gravity.TryLockGravity(this, GravityOverride.ForcedOff);
        }

        public void End(IXRSelectInteractor interactor)
        {
            for (int i = 0; i < _grips.Count; i++)
            {
                if (_grips[i].Interactor != interactor)
                    continue;
                _grips.RemoveAt(i);
                // The other hand takes over from where it is now.
                if (i == _grips.Count && i > 0)
                {
                    Grip last = _grips[i - 1];
                    last.Anchor = last.Frame.InverseTransformPoint(last.Interactor.transform.position);
                    _grips[i - 1] = last;
                }
                if (_grips.Count == 0)
                    Finish();
                else
                    TellRig();
                return;
            }
        }

        void Finish()
        {
            TryEndLocomotion();
            if (_gravity != null)
            {
                _gravity.UnlockGravity(this);
                _gravity.ResetFallForce();
            }
            if (_rig != null)
                TellRig();
        }

        void TellRig() => _rig.SetClimbing(GripOf(_hands[0].interactor) >= 0, GripOf(_hands[1].interactor) >= 0);

        void Update()
        {
            UpdateFatigue();
            if (_grips.Count == 0)
                return;

            Grip grip = _grips[_grips.Count - 1];
            if (grip.Frame == null)
            {
                End(grip.Interactor);
                return;
            }
            if (locomotionState == LocomotionState.Preparing)
                TryStartLocomotionImmediately();
            else if (locomotionState != LocomotionState.Moving)
                TryPrepareLocomotion();
            _movement.Hand = grip.Interactor.transform;
            _movement.Hold = grip.Frame.TransformPoint(grip.Anchor);
            // A seat keeps its own direction.
            _movement.Turn = _grips.Count > 1 && !_rig.IsSeated
                ? _turn.Step(_origin.InverseTransformVector(_grips[0].Interactor.transform.position - _movement.Hand.position))
                : 0f;
            TryQueueTransformation(_movement);
        }

        void UpdateFatigue()
        {
            PlayerSettings settings = _rig.Settings;
            if (settings == null)
                return;
            if (!settings.climbFatigue)
            {
                for (int i = 0; i < _hands.Length; i++)
                    SetStrength(i, 1f);
                return;
            }

            // Standing on something or sitting takes the weight off the hands.
            bool supported = _rig.IsSeated || _gravity.isGrounded;
            float load = _grips.Count > 0 && !supported
                ? ClimbFatigue.LoadPerHand(settings.playerKg + CarriedKg(), _grips.Count)
                : 0f;
            for (int i = 0; i < _hands.Length; i++)
            {
                int grip = GripOf(_hands[i].interactor);
                SetStrength(i, ClimbFatigue.Step(_strength[i], grip >= 0 ? load : 0f, settings.playerKg,
                    settings.climbRestKg, settings.climbEnduranceSeconds, Time.deltaTime));
                if (grip < 0)
                    continue;
                if (_strength[i] <= 0f)
                {
                    _exhausted[i] = true;
                    _hands[i].interactor.interactionManager.SelectCancel(_grips[grip].Interactor, _grips[grip].Hold);
                }
                else if (_strength[i] < WarnStrength && Time.time >= _nextPulse[i] && _hands[i].haptics != null)
                {
                    // Pulses get stronger and faster as the hand gives out.
                    float weakness = 1f - _strength[i] / WarnStrength;
                    _hands[i].haptics.SendHapticImpulse(Mathf.Lerp(0.2f, 0.9f, weakness), 0.05f);
                    _nextPulse[i] = Time.time + Mathf.Lerp(0.6f, 0.12f, weakness);
                }
            }
        }

        void SetStrength(int hand, float strength)
        {
            _strength[hand] = strength;
            if (strength >= RegrabStrength)
                _exhausted[hand] = false;
            if (_hands[hand].visual != null)
                _hands[hand].visual.SetFatigue(1f - strength);
        }

        // Objects held in the hands that are not climbing add to the load.
        float CarriedKg()
        {
            float total = 0f;
            for (int i = 0; i < _hands.Length; i++)
            {
                XRBaseInteractor interactor = _hands[i].interactor;
                IXRSelectInteractable held = interactor.hasSelection && GripOf(interactor) < 0
                    ? interactor.interactablesSelected[0]
                    : null;
                if (held != _carried[i])
                {
                    _carried[i] = held;
                    _carriedKg[i] = held != null && held.transform.TryGetComponent(out Rigidbody body) ? body.mass : 0f;
                }
                total += _carriedKg[i];
            }
            return total;
        }

        int IndexOf(IXRSelectInteractor interactor)
        {
            for (int i = 0; i < _hands.Length; i++)
            {
                if (ReferenceEquals(_hands[i].interactor, interactor))
                    return i;
            }
            return -1;
        }

        int GripOf(XRBaseInteractor interactor)
        {
            for (int i = 0; i < _grips.Count; i++)
            {
                if (ReferenceEquals(_grips[i].Interactor, interactor))
                    return i;
            }
            return -1;
        }

        bool IGravityController.TryLockGravity(GravityOverride gravityOverride) => _gravity.TryLockGravity(this, gravityOverride);
        void IGravityController.RemoveGravityLock() => _gravity.UnlockGravity(this);
        void IGravityController.OnGroundedChanged(bool isGrounded) { }
        void IGravityController.OnGravityLockChanged(GravityOverride gravityOverride) { }
    }
}
