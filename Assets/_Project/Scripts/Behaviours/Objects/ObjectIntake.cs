using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VrBaseline.Behaviours.Objects
{
    // Pulls an object into a machine and removes it. From the first moment on nothing can touch or grab it.
    public sealed class ObjectIntake : MonoBehaviour
    {
        Transform _machine;
        Vector3 _from;
        Vector3 _to;
        Vector3 _scale;
        bool _shrink;
        float _duration;
        float _time;
        Action _done;

        public static void Begin(GameObject target, Transform machine, Vector3 to, float duration, bool shrink, Action done)
        {
            var intake = target.AddComponent<ObjectIntake>();
            intake._machine = machine;
            intake._from = machine.InverseTransformPoint(target.transform.position);
            intake._to = to;
            intake._scale = target.transform.localScale;
            intake._shrink = shrink;
            intake._duration = Mathf.Max(0.01f, duration);
            intake._done = done;

            foreach (XRBaseInteractable interactable in target.GetComponentsInChildren<XRBaseInteractable>())
                interactable.enabled = false;
            foreach (Collider part in target.GetComponentsInChildren<Collider>())
                part.enabled = false;
            if (target.TryGetComponent(out Rigidbody body))
            {
                body.interpolation = RigidbodyInterpolation.None;
                body.isKinematic = true;
            }
        }

        void LateUpdate()
        {
            if (_machine == null)
            {
                Destroy(gameObject);
                return;
            }
            _time += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, _time / _duration);
            transform.position = _machine.TransformPoint(Vector3.Lerp(_from, _to, progress));
            if (_shrink)
                transform.localScale = _scale * (1f - progress);
            if (_time < _duration)
                return;
            gameObject.SetActive(false);
            Destroy(gameObject);
            _done?.Invoke();
        }
    }
}
