using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Can be pushed and toppled but not grabbed.
    [CatalogBehaviour("physical", typeof(PhysicalSettings), Description = "Falls and gets pushed around, but cannot be picked up.",
        Motion = ObjectMotion.Free)]
    [RequireComponent(typeof(Rigidbody))]
    public class PhysicalBody : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour
    {
        PhysicalSettings _settings = new PhysicalSettings();
        Rigidbody _body;

        public void Configure(object settings)
        {
            _settings = (PhysicalSettings)settings;
            if (_body != null)
                ApplySettings();
        }

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            ApplySettings();
        }

        void ApplySettings() => _body.collisionDetectionMode = _settings.fast
            ? CollisionDetectionMode.ContinuousDynamic
            : CollisionDetectionMode.Discrete;

        void OnEnable()
        {
            ObjectRules.Changed += ApplyRules;
            ApplyRules();
        }

        void OnDisable() => ObjectRules.Changed -= ApplyRules;

        void ApplyRules()
        {
            _body.isKinematic = !ObjectRules.Simulate;
            _body.useGravity = ObjectRules.Gravity;
        }
    }
}
