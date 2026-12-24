using System;
using UnityEngine;

namespace VrBaseline.Player
{
    // Keeps the one estimate of the player's body that everything below the head reads from. Runs before them.
    [DefaultExecutionOrder(-210)]
    public class PlayerBody : MonoBehaviour
    {
        const string SavedKey = "BodyMeasures";
        // Further than this in one picture is a teleport, not a walk.
        const float Jump = 0.5f;
        // Seconds into a fall. A jump off a crate is over before.
        const float LiesDownFrom = 0.5f;
        const float LiesFrom = 1.3f;
        const float GetUpTime = 0.3f;
        // On a real step: as soon as the eyes are higher by this share of it. Until the body is this far beside it.
        const float RisesFrom = 0.5f;
        const float BesideStep = 0.12f;
        const float StepSpeed = 1.5f;

        [SerializeField] Transform _rig;
        [SerializeField] Transform _head;
        [SerializeField] Transform _leftHand;
        [SerializeField] Transform _rightHand;
        [SerializeField] RealFurniture _furniture;

        readonly BodyEstimate _estimate = new BodyEstimate();
        BodyMeasures _measures;
        BodyMeasures _guessed;
        PlayerRig _player;
        Matrix4x4 _lastRig;
        float _fallTime;
        // The real step the player stands on.
        RealThing _step;

        public event Action LookChanged;

        public BodyLook Look { get; private set; } = new BodyLook();

        // In the space of the rig.
        public BodyEstimate Estimate => _estimate;

        // False until the player has measured themselves, or has said they do not want to.
        public bool IsMeasured => PlayerPrefs.HasKey(SavedKey);

        // What applies now, also when it is guessed.
        public BodyMeasures Measures
        {
            get
            {
                if (_measures.automatic)
                {
                    _guessed = BodyMeasures.Of(_estimate.StandingEyes, _estimate.ArmLength);
                    _measures.height = _guessed.height;
                    _measures.arm = _guessed.arm;
                }
                return _measures;
            }
        }

        // On the floor of the rig, in the world. Side: -1 left, 1 right.
        public Vector3 Foot(float side) => _rig.TransformPoint(_estimate.Foot(side));

        // How high the real step under a foot is, in the world. Only while the player stands on it.
        public bool TryGetStep(Vector3 foot, out float height)
        {
            RealThing step = _step != null ? _furniture.StepBelow(_furniture.ToRoom(foot), 0f) : null;
            height = step != null ? _furniture.ToWorld(new Vector3(0f, step.Top, 0f)).y : 0f;
            return step != null;
        }

        // Where the arms steer a fall to: level, in the world, at most 1 long.
        public Vector3 FallDirection =>
            _rig.rotation * FallSteering.Direction(_estimate, _rig.InverseTransformPoint(_leftHand.position), _rig.InverseTransformPoint(_rightHand.position));

        // Also after changing the look in place.
        public void SetLook(BodyLook look)
        {
            Look = look;
            LookChanged?.Invoke();
        }

        public void Replace(BodyMeasures measures)
        {
            _measures = measures;
            _guessed = null;
            Apply();
        }

        // Call after changing Measures in place.
        public void Apply()
        {
            // Whoever changes a guess knows better.
            if (_measures.automatic && _guessed != null && (_measures.height != _guessed.height || _measures.arm != _guessed.arm))
                _measures.automatic = false;
            _guessed = null;
            UseMeasures();
            PlayerPrefs.SetString(SavedKey, JsonUtility.ToJson(_measures));
            PlayerPrefs.Save();
        }

        void UseMeasures()
        {
            if (_measures.automatic)
                _estimate.ForgetSize();
            else
                _estimate.SetSize(_measures.Eyes, _measures.Arm);
        }

        void Awake()
        {
            _player = _rig.GetComponent<PlayerRig>();
            _lastRig = _rig.localToWorldMatrix;
            _measures = new BodyMeasures();
            string saved = PlayerPrefs.GetString(SavedKey, "");
            if (saved.Length > 0)
                JsonUtility.FromJsonOverwrite(saved, _measures);
            UseMeasures();
        }

        void Update()
        {
            Quaternion toRig = Quaternion.Inverse(_rig.rotation);
            Vector3 head = _rig.InverseTransformPoint(_head.position);
            _fallTime = _player.IsFalling ? _fallTime + Time.deltaTime : 0f;
            _estimate.Lying = Mathf.Max(Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LiesDownFrom, LiesFrom, _fallTime)), _estimate.Lying - Time.deltaTime / GetUpTime);
            _estimate.Seat = SeatInRig(_player.IsVehicle ? null : _player.Seat, toRig);
            FindStep(head, toRig * _head.rotation);
            _lastRig = Matrix4x4.TRS(_player.Step.position, _player.Step.rotation, Vector3.one) * _lastRig;
            _estimate.Move(head, toRig * _head.rotation,
                _rig.InverseTransformPoint(_leftHand.position), toRig * _leftHand.rotation,
                _rig.InverseTransformPoint(_rightHand.position), toRig * _rightHand.rotation, Time.deltaTime, Ride(head, toRig));
            _lastRig = _rig.localToWorldMatrix;
        }

        // Leaning over a step does not make the player any taller, standing on it does.
        void FindStep(Vector3 head, Quaternion headTurn)
        {
            Vector3 neck = BodyEstimate.NeckOf(head, headTurn);
            RealThing below = _player.IsSupported || _player.IsFalling || _player.IsVehicle ? null
                : _furniture.StepBelow(_furniture.ToRoom(_rig.TransformPoint(neck)), _step != null ? BesideStep : 0f);
            if (below != null && _step == null && BodyEstimate.EyesAbove(neck) < _estimate.StandingEyes + below.Top * RisesFrom)
                below = null;
            _step = below;
            _estimate.Floor = Mathf.MoveTowards(_estimate.Floor, below != null ? below.Top : 0f, StepSpeed * Time.deltaTime);
        }

        Pose? SeatInRig(ISeat seat, Quaternion toRig)
        {
            if (seat == null)
                return null;
            Transform frame = seat.Frame;
            return new Pose(_rig.InverseTransformPoint(frame.position + frame.up * seat.EyeHeight), toRig * frame.rotation);
        }

        // How fast the player goes by walking, as opposed to being pulled, carried or falling. Measured below the
        // head, so turning around it is no movement.
        Vector3 Ride(Vector3 head, Quaternion toRig)
        {
            Vector3 moved = _head.position - _lastRig.MultiplyPoint3x4(head);
            if (_player.IsSupported || _player.IsFalling || Time.deltaTime <= 0f || moved.sqrMagnitude > Jump * Jump)
                return Vector3.zero;
            return toRig * moved / Time.deltaTime;
        }
    }
}
