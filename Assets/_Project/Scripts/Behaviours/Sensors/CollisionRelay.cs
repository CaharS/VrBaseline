using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Sensors
{
    // Unity only tells the object with the body or the collider, which is not always the one that wants to know.
    sealed class CollisionRelay : MonoBehaviour
    {
        public event Action<Collision> Entered;

        void OnCollisionEnter(Collision collision) => Entered?.Invoke(collision);
    }
}
