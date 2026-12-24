using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Takes the player along with what they stand on or hold on to: a tram, a lift, a turntable. In a seat, the seat does.
    // Runs after whatever moves by itself, and before everything that asks where the player is.
    [DefaultExecutionOrder(-305)]
    public class PlayerRide : MonoBehaviour
    {
        const float ProbeUp = 0.5f;
        const float ProbeDown = 0.3f;
        // Further than this since the last frame, the player is somewhere else and not carried there.
        const float Jump = 0.5f;
        const float FullVignetteSpeed = 4f;
        const float FullVignetteTurn = 60f;

        [SerializeField] PlayerRig _rig;
        [SerializeField] ClimbLocomotion _climb;
        [SerializeField] Transform _head;
        [SerializeField] MotionVignette _vignette;

        Transform _transform;
        // Asked last whether it moves by itself, and the answer.
        Transform _asked;
        bool _askedMoves;
        // Null while nothing takes the player along.
        Transform _frame;
        Pose _last;
        Vector3 _lastPosition;
        bool _darkens;

        void Awake() => _transform = transform;

        void OnDisable() => Forget();

        void Update()
        {
            _rig.Step = Pose.identity;
            if (_rig.IsEditing || _rig.IsSeated || _rig.IsFalling)
            {
                Forget();
                return;
            }
            if (_frame != null && (_transform.position - _lastPosition).sqrMagnitude < Jump * Jump)
                Carry();
            FindFrame();
            if (_frame != null)
                _last = new Pose(_frame.position, _frame.rotation);
            _lastPosition = _transform.position;
        }

        void Carry()
        {
            var now = new Pose(_frame.position, _frame.rotation);
            // Compared with ==, a slow turn would count as none.
            if (now.position.Equals(_last.position) && now.rotation.Equals(_last.rotation))
            {
                Darken(0f, 0f);
                return;
            }
            Quaternion turned = now.rotation * Quaternion.Inverse(_last.rotation);
            Vector3 from = _transform.position;
            Vector3 to = now.position + turned * (from - _last.position);
            // The player stays upright, whatever it does.
            float yaw = Yaw(turned);
            Quaternion turn = Quaternion.AngleAxis(yaw, Vector3.up);
            _transform.SetPositionAndRotation(to, turn * _transform.rotation);
            Physics.SyncTransforms();

            var step = new Pose(to - turn * from, turn);
            _rig.Step = step;
            for (int i = 0; i < PhysicsHand.All.Count; i++)
                PhysicsHand.All[i].Carry(step);
            if (Time.deltaTime > 0f)
                Darken((to - from).magnitude / Time.deltaTime, Mathf.Abs(yaw) / Time.deltaTime);
        }

        // Vector3.SignedAngle rounds the turn of a single frame to nothing.
        internal static float Yaw(Quaternion turn) => 2f * Mathf.Rad2Deg * Mathf.Atan2(turn.y * Mathf.Sign(turn.w), Mathf.Abs(turn.w));

        // Leaning out of a window there may be nothing below for a while: then it is still the same.
        void FindFrame()
        {
            Transform below = _climb.Hold;
            if (below == null)
            {
                Vector3 head = _head.position;
                var from = new Vector3(head.x, _transform.position.y + ProbeUp, head.z);
                if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, ProbeUp + ProbeDown, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore))
                    return;
                below = hit.collider.transform;
            }
            if (below != _asked)
            {
                _asked = below;
                _askedMoves = below.GetComponentInParent<ICarrier>() != null;
            }
            _frame = _askedMoves ? below : null;
            if (_frame == null)
                Darken(0f, 0f);
        }

        void Forget()
        {
            _frame = null;
            if (_rig != null)
                _rig.Step = Pose.identity;
            Darken(0f, 0f);
        }

        void Darken(float speed, float turn)
        {
            float motion = _rig != null && _rig.Settings != null && _rig.Settings.vehicleVignette ? Mathf.Max(speed / FullVignetteSpeed, turn / FullVignetteTurn) : 0f;
            // A seat uses it as well.
            if (_vignette == null || motion == 0f && !_darkens)
                return;
            _darkens = motion > 0f;
            _vignette.SetMotion(motion);
        }
    }
}
