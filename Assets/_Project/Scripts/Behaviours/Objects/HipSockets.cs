using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Two sockets on the belt of the player's body. They never leave it, tilt with it when the body leans, and stay on it
    // when the player leaves it behind for a vehicle.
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
            bool worn = settings != null && settings.hipSockets && settings.grab && !_rig.IsEditing && (!_rig.IsVehicle || _rig.OwnPlace.HasValue);
            for (int i = 0; i < _sockets.Length; i++)
                _sockets[i].SetActive(worn);
            Place();
        }

        void Update() => Place();

        // In the rig's own space, so turning and moving the rig takes the hips along.
        void Place()
        {
            BodyEstimate body = _rig.Body.Estimate;
            if (_rig.OwnPlace is Pose place)
            {
                _transform.SetPositionAndRotation(place.position + place.rotation * body.Waist, place.rotation * body.WaistTurn);
                _transform.localScale = Vector3.one / _rig.transform.lossyScale.x;
                return;
            }
            _transform.SetLocalPositionAndRotation(body.Waist, body.WaistTurn);
            _transform.localScale = Vector3.one;
        }
    }
}
