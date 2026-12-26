using UnityEngine;

namespace VrBaseline.Player
{
    // Tells the obstacles what bumped into one of them. On the object with the collider, as nothing else hears of it.
    public class RealObstacle : MonoBehaviour
    {
        internal RealObstacles Owner;

        void OnCollisionEnter(Collision collision)
        {
            if (collision.rigidbody != null)
                Owner.OnTouched(collision.rigidbody);
        }
    }
}
