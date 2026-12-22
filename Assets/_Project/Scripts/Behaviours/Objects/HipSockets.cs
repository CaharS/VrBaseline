using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Two sockets that stay on the player's hips. There is no tracked waist: height and place come from the
    // head, and the hips turn after it. While the player looks down for the hip they stay where they are.
    [DefaultExecutionOrder(-200)]
    public class HipSockets : MonoBehaviour
    {
        const float HipHeight = 0.57f;
        const float LowestHip = 0.35f;
        const float BehindEyes = 0.06f;
        const float LookingDown = -0.5f;
        const float FreeYaw = 15f;
        const float FreeYawLookingDown = 60f;
        const float TurnTime = 0.2f;

        [SerializeField] PlayerRig _rig;
        [SerializeField] Transform _head;
        [SerializeField] GameObject[] _sockets;

        Transform _transform;
        Transform _origin;
        float _yaw;

        void Awake()
        {
            _transform = transform;
            _origin = _rig.transform;
        }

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
            Vector3 head = _origin.InverseTransformPoint(_head.position);
            Vector3 look = _origin.InverseTransformDirection(_head.forward);
            // Looking down at the hip turns the forward direction unreliable; the head's up vector takes over.
            Vector3 ahead = look.y < -0.7f ? _origin.InverseTransformDirection(_head.up) : look;
            float away = Mathf.DeltaAngle(_yaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg);
            float past = Mathf.Abs(away) - (look.y < LookingDown ? FreeYawLookingDown : FreeYaw);
            if (past > 0f)
                _yaw += Mathf.Sign(away) * past * (1f - Mathf.Exp(-Time.deltaTime / TurnTime));

            Quaternion turn = Quaternion.Euler(0f, _yaw, 0f);
            var waist = new Vector3(head.x, Mathf.Max(LowestHip, head.y * HipHeight), head.z);
            _transform.localPosition = waist + turn * Vector3.back * BehindEyes;
            _transform.localRotation = turn;
        }
    }
}
