using System;
using UnityEngine;

namespace VrBaseline.Player
{
    // Keeps the one estimate of the player's body that everything below the head reads from. Runs before them.
    [DefaultExecutionOrder(-210)]
    public class PlayerBody : MonoBehaviour
    {
        const string SavedKey = "BodyMeasures";

        [SerializeField] Transform _rig;
        [SerializeField] Transform _head;
        [SerializeField] Transform _leftHand;
        [SerializeField] Transform _rightHand;

        readonly BodyEstimate _estimate = new BodyEstimate();
        BodyMeasures _measures;
        BodyMeasures _guessed;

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
            _measures = new BodyMeasures();
            string saved = PlayerPrefs.GetString(SavedKey, "");
            if (saved.Length > 0)
                JsonUtility.FromJsonOverwrite(saved, _measures);
            UseMeasures();
        }

        void Update()
        {
            Quaternion toRig = Quaternion.Inverse(_rig.rotation);
            _estimate.Move(_rig.InverseTransformPoint(_head.position), toRig * _head.rotation,
                _rig.InverseTransformPoint(_leftHand.position), toRig * _leftHand.rotation,
                _rig.InverseTransformPoint(_rightHand.position), toRig * _rightHand.rotation, Time.deltaTime);
        }
    }
}
