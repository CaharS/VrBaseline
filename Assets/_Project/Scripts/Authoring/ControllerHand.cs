using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace VrBaseline.Authoring
{
    // A controller as an editing tool, and the beam it shows.
    [Serializable]
    public sealed class ControllerHand : EditHand
    {
        const float BeamWidth = 0.003f;

        [SerializeField] Transform _controller;
        [SerializeField] InputActionReference _grip;
        [SerializeField] InputActionReference _trigger;
        [SerializeField] InputActionReference _stick;
        [SerializeField] HapticImpulsePlayer _haptics;

        LineRenderer _beam;

        public override Transform Controller => _controller;
        public override Pose Pose => new Pose(_controller.position, _controller.rotation);
        public override Ray Ray => new Ray(_controller.position, _controller.forward);
        public override Vector2 Stick => _stick.action.ReadValue<Vector2>();
        public override bool CanTouch => true;

        protected override void Read(out bool grip, out bool trigger)
        {
            grip = _grip.action.IsPressed();
            trigger = _trigger.action.IsPressed();
        }

        internal override void Buzz(float strength)
        {
            if (_haptics != null)
                _haptics.SendHapticImpulse(strength, 0.03f);
        }

        internal override void ShowBeam(Material material, float length, Color color, float viewScale)
        {
            if (_beam == null)
            {
                // In the controller's own space, so it moves with every late tracking update.
                var target = new GameObject("Edit Beam") { layer = LayerMask.NameToLayer("UI") };
                target.transform.SetParent(_controller, false);
                _beam = target.AddComponent<LineRenderer>();
                _beam.useWorldSpace = false;
                _beam.sharedMaterial = material;
                _beam.positionCount = 2;
                _beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            _beam.gameObject.SetActive(true);
            _beam.widthMultiplier = BeamWidth * viewScale;
            _beam.SetPosition(1, new Vector3(0f, 0f, length / viewScale));
            _beam.startColor = color;
            color.a *= 0.35f;
            _beam.endColor = color;
        }

        internal override void HideBeam()
        {
            if (_beam != null)
                _beam.gameObject.SetActive(false);
        }
    }
}
