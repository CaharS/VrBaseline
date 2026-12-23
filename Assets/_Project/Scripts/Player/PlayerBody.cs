using UnityEngine;

namespace VrBaseline.Player
{
    // Keeps the one estimate of the player's body that everything below the head reads from. Runs before them.
    [DefaultExecutionOrder(-210)]
    public class PlayerBody : MonoBehaviour
    {
        [SerializeField] Transform _rig;
        [SerializeField] Transform _head;
        [SerializeField] Transform _leftHand;
        [SerializeField] Transform _rightHand;

        readonly BodyEstimate _estimate = new BodyEstimate();

        // In the space of the rig.
        public BodyEstimate Estimate => _estimate;

        // On the floor of the rig, in the world. Side: -1 left, 1 right.
        public Vector3 Foot(float side) => _rig.TransformPoint(_estimate.Foot(side));

        void Update()
        {
            Quaternion toRig = Quaternion.Inverse(_rig.rotation);
            _estimate.Move(_rig.InverseTransformPoint(_head.position), toRig * _head.rotation, _rig.InverseTransformPoint(_leftHand.position),
                _rig.InverseTransformPoint(_rightHand.position), Time.deltaTime);
        }
    }
}
