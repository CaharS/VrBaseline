using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    // Lets a rolling or spinning object slow down gently and come to rest, where it also stops costing anything.
    // It works only through the spin and only while the object lies on something, so throws, falls and pushes
    // are the same as without it.
    [RequireComponent(typeof(Rigidbody))]
    public class EcoMotion : MonoBehaviour
    {
        // Share of the spin taken each second. Friction hands about a third of it on to a rolling ball's speed.
        const float Damping = 1.6f;
        // Slower than this the brake grows, so the last bit of rolling does not drag on.
        const float SlowSpeed = 0.15f;
        const float MaxDamping = 8f;
        // Cosine: how straight the middle has to be above the contact to call it rolling and not tipping over.
        const float RollingCos = 0.98f;

        Rigidbody _body;
        float _ownDamping;
        bool _braking;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _ownDamping = _body.angularDamping;
        }

        void OnDisable() => Release();

        // Not called for an object at rest.
        void OnCollisionStay(Collision collision)
        {
            if (!ObjectRules.Eco)
            {
                Release();
                return;
            }
            ContactPoint contact = collision.GetContact(0);
            // The contact is where the object was before this step moved it on.
            Vector3 middle = _body.worldCenterOfMass - _body.linearVelocity * Time.fixedDeltaTime;
            float damping = DampingFor(_body.angularVelocity, middle - contact.point, contact.normal);
            if (damping <= 0f)
            {
                Release();
                return;
            }
            _braking = true;
            _body.angularDamping = Mathf.Max(_ownDamping, damping);
        }

        void OnCollisionExit(Collision collision) => Release();

        void Release()
        {
            if (!_braking)
                return;
            _braking = false;
            _body.angularDamping = _ownDamping;
        }

        // arm: from the contact to the centre of mass. 0 = still or tipping over, and left alone.
        internal static float DampingFor(Vector3 spin, Vector3 arm, Vector3 normal)
        {
            float rate = spin.magnitude;
            if (rate < 1e-4f)
                return 0f;
            // Along the axis it does not matter where a lying cylinder touches the ground.
            Vector3 lever = Vector3.ProjectOnPlane(arm, spin / rate);
            float length = lever.magnitude;
            bool turnsInPlace = length < 0.1f * arm.magnitude;
            if (!turnsInPlace && Vector3.Dot(lever, normal) < RollingCos * length)
                return 0f;
            float speed = Mathf.Max(rate * arm.magnitude, 1e-4f);
            return Mathf.Min(MaxDamping, Damping * (1f + SlowSpeed / speed));
        }
    }
}
