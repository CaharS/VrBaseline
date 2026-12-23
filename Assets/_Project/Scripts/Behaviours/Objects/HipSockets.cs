using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Two sockets on the belt of the player's body. They stay upright when the body leans, and lie further ahead on
    // the thighs of a player who sits: there the belt itself is hard to see.
    [DefaultExecutionOrder(-200)]
    public class HipSockets : MonoBehaviour
    {
        static readonly Vector3 OnThighs = new Vector3(0f, 0.06f, 0.27f);

        [SerializeField] PlayerRig _rig;
        [SerializeField] GameObject[] _sockets;

        Transform _transform;

        void Awake() => _transform = transform;

        void OnEnable()
        {
            _rig.SettingsApplied += Apply;
            Apply();
        }

        void OnDisable() => _rig.SettingsApplied -= Apply;

        void Apply()
        {
            PlayerSettings settings = _rig.Settings;
            bool worn = settings != null && settings.hipSockets && settings.grab && !_rig.IsEditing;
            for (int i = 0; i < _sockets.Length; i++)
                _sockets[i].SetActive(worn);
        }

        // In the rig's own space, so turning and moving the rig takes the hips along.
        void Update()
        {
            BodyEstimate body = _rig.Body.Estimate;
            _transform.localPosition = body.Waist + body.Facing * OnThighs * body.Sitting;
            _transform.localRotation = body.Facing;
        }
    }
}
