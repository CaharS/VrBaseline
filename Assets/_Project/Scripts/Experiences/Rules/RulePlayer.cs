using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Experiences.Rules
{
    public class RulePlayer : MonoBehaviour, IRulePlayer
    {
        const string DefaultEnding = "The end";

        [SerializeField] ExperienceSession _session;
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] PlayerRig _rig;
        [SerializeField] Transform _head;
        [SerializeField] Respawner _respawner;
        [SerializeField] PromptPanel _prompt;
        [SerializeField] ViewEffects _view;

        HapticImpulsePlayer[] _haptics;
        bool _asks;

        void Awake() => _haptics = _rig.GetComponentsInChildren<HapticImpulsePlayer>(true);

        void OnEnable() => _session.Changing += Forget;

        void OnDisable() => _session.Changing -= Forget;

        public void Bring(Vector3 position, Vector3 forward)
        {
            forward.y = 0f;
            _respawner.Bring(position, forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward);
        }

        public void PutBack() => _respawner.Respawn();

        public void Remember()
        {
            Vector3 head = _head.position;
            _respawner.SpawnPoint.SetPositionAndRotation(new Vector3(head.x, _rig.transform.position.y, head.z), Quaternion.Euler(0f, _head.eulerAngles.y, 0f));
        }

        public void SetEdges(ViewEdges edges, float strength, float seconds) => _view.SetEdges(edges, strength, seconds);

        public void SetFilter(ViewFilter filter, float strength, float seconds) => _view.SetFilter(filter, strength, seconds);

        public void Vibrate(float strength, float seconds)
        {
            for (int i = 0; i < _haptics.Length; i++)
                _haptics[i].SendHapticImpulse(Mathf.Clamp01(strength), seconds);
        }

        // The world stays as it is, but no rule goes on.
        public void Finish(string words)
        {
            _loader.Rules.IsOver = true;
            _asks = true;
            _prompt.Ask(string.IsNullOrEmpty(words) ? DefaultEnding : words, ("Again", _session.Restart), ("Hub", _session.ReturnToHub), ("Stay", null));
        }

        void Forget()
        {
            _view.Forget();
            if (_asks)
                _prompt.Close();
            _asks = false;
        }
    }
}
