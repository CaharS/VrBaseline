using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Two sockets on the belt of the player's body. They never leave it, and tilt with it when the body leans.
    [DefaultExecutionOrder(-200)]
    public class HipSockets : MonoBehaviour
    {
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
            bool worn = settings != null && settings.hipSockets && settings.grab && !_rig.IsEditing && !_rig.IsVehicle;
            for (int i = 0; i < _sockets.Length; i++)
                _sockets[i].SetActive(worn);
        }

        // In the rig's own space, so turning and moving the rig takes the hips along.
        void Update()
        {
            BodyEstimate body = _rig.Body.Estimate;
            _transform.localPosition = body.Waist;
            _transform.localRotation = body.WaistTurn;
        }
    }
}
