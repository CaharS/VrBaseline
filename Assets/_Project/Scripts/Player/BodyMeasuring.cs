using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace VrBaseline.Player
{
    // Asks the player to stand with the arms held out, and takes their height and the length of their arms from that.
    // Comes by itself the first time the game runs, and when asked for.
    public class BodyMeasuring : MonoBehaviour
    {
        const string Request = "Stand up straight and hold both arms\nout to the sides, like a T.";
        const string Wait = "Good. Hold still...";

        const float StartDelay = 2.5f;
        const float LowestHead = 0.9f;
        const float HoldTime = 1.2f;
        const float Still = 0.06f;
        const float TickTime = 0.15f;
        // The question comes along when the player turns or walks away from it.
        const float MostAside = 70f;
        const float Furthest = 1.5f;

        [SerializeField] PlayerRig _rig;
        [SerializeField] PlayerBody _body;
        [SerializeField] PromptPanel _prompt;
        [Tooltip("Raises the player in seated experiences.")]
        [SerializeField] Transform _stanceOffset;
        [SerializeField] Transform _head;
        [SerializeField] Transform _leftHand;
        [SerializeField] Transform _rightHand;
        [SerializeField] HapticImpulsePlayer[] _haptics;

        bool _measuring;
        float _worn;
        float _held;
        float _nextTick;
        int _samples;
        float _eyes;
        float _span;
        Vector3 _leftWrist;
        Vector3 _rightWrist;

        void Update()
        {
            if (_measuring)
                Measure();
            else if (!_body.IsMeasured)
                WaitForPlayer();
        }

        public void Begin()
        {
            _measuring = true;
            Restart();
            _prompt.Ask(Request, ("Skip", Skip));
        }

        // Before anybody wears the headset there is nobody to ask.
        void WaitForPlayer()
        {
            bool ready = ToRoom(_head.position).y > LowestHead && !_prompt.IsOpen && !_rig.IsEditing;
            _worn = ready ? _worn + Time.unscaledDeltaTime : 0f;
            if (_worn > StartDelay)
                Begin();
        }

        void Skip()
        {
            _measuring = false;
            // Not asked again by itself.
            if (!_body.IsMeasured)
                _body.Apply();
        }

        void Measure()
        {
            if (!_prompt.IsOpen)
            {
                _measuring = false;
                return;
            }

            Quaternion headTurn = ToRoom(_head.rotation);
            Vector3 neck = BodyEstimate.NeckOf(ToRoom(_head.position), headTurn);
            Vector3 left = Wrist(_leftHand);
            Vector3 right = Wrist(_rightHand);
            if (!ArmsOut.TryRead(neck, headTurn * Vector3.forward, left, right, out float span))
            {
                if (_samples > 0)
                    Restart();
                if (IsPromptLost())
                    Begin();
                return;
            }

            if (_samples > 0 && ((left - _leftWrist).sqrMagnitude > Still * Still || (right - _rightWrist).sqrMagnitude > Still * Still))
                Restart();
            if (_samples == 0)
            {
                _leftWrist = left;
                _rightWrist = right;
                _prompt.SetMessage(Wait);
            }
            _samples++;
            _eyes += BodyEstimate.EyesAbove(neck);
            _span += span;
            _held += Time.unscaledDeltaTime;
            if (_held >= HoldTime)
                Finish();
            else if (_held >= _nextTick)
            {
                _nextTick += TickTime;
                Buzz(Mathf.Lerp(0.1f, 0.4f, _held / HoldTime), 0.03f);
            }
        }

        void Finish()
        {
            _measuring = false;
            BodyMeasures measures = BodyMeasures.FromPose(_eyes / _samples, _span / _samples);
            _body.Replace(measures);
            Buzz(0.8f, 0.25f);
            _prompt.Ask($"Height {measures.height} cm, arms {measures.arm} cm.\nBoth can be changed on the wrist panel.", ("Fine", null), ("Measure again", Begin));
        }

        void Restart()
        {
            _held = _nextTick = _eyes = _span = 0f;
            _samples = 0;
            _prompt.SetMessage(Request);
        }

        bool IsPromptLost()
        {
            Vector3 way = ToRoom(_prompt.transform.position) - ToRoom(_head.position);
            Vector3 look = ToRoom(_head.rotation) * Vector3.forward;
            way.y = look.y = 0f;
            return way.magnitude > Furthest || Vector3.Angle(way, look) > MostAside;
        }

        Vector3 Wrist(Transform hand) => ToRoom(hand.position) + ToRoom(hand.rotation) * ArmPose.HandToWrist;

        // The room the player really stands in, with its floor at 0.
        Vector3 ToRoom(Vector3 position) => _rig.transform.InverseTransformPoint(position) - _stanceOffset.localPosition;

        Quaternion ToRoom(Quaternion rotation) => Quaternion.Inverse(_rig.transform.rotation) * rotation;

        void Buzz(float strength, float seconds)
        {
            for (int i = 0; i < _haptics.Length; i++)
                _haptics[i].SendHapticImpulse(strength, seconds);
        }
    }
}
