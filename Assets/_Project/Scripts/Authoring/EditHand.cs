using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // One controller used as an editing tool: what it presses, what it points at and the beam it shows.
    [Serializable]
    public sealed class EditHand
    {
        const float BeamWidth = 0.003f;

        [SerializeField] Transform _controller;
        [SerializeField] InputActionReference _grip;
        [SerializeField] InputActionReference _trigger;
        [SerializeField] InputActionReference _stick;
        [SerializeField] HapticImpulsePlayer _haptics;

        LineRenderer _beam;

        // The object pointed at or touched, and its box in its own axes.
        internal ExperienceObject Target;
        internal Bounds TargetBounds;
        internal Collider TargetCollider;
        // Of the selected object; -1 when none is pointed at.
        internal int Handle = -1;
        internal bool Touches;
        internal float Distance;
        internal bool HoldsSpace;
        // Points at the plug for a new cable, or at the cable of a rule, which is this far away.
        internal bool OnPlug;
        internal string Cable;
        internal float CableDistance;

        public Transform Controller => _controller;
        public Pose Pose => new Pose(_controller.position, _controller.rotation);
        public Ray Ray => new Ray(_controller.position, _controller.forward);
        public Vector2 Stick => _stick.action.ReadValue<Vector2>();
        public bool GripPressed { get; private set; }
        public bool GripHeld { get; private set; }
        public bool TriggerPressed { get; private set; }
        public bool TriggerHeld { get; private set; }

        // Once a frame. Compared here because the input system forgets a press that arrives between two frames.
        internal void Read()
        {
            bool grip = _grip.action.IsPressed();
            GripPressed = grip && !GripHeld;
            GripHeld = grip;
            bool trigger = _trigger.action.IsPressed();
            TriggerPressed = trigger && !TriggerHeld;
            TriggerHeld = trigger;
        }

        internal void ClearTarget()
        {
            Target = null;
            TargetCollider = null;
            Handle = -1;
            Touches = false;
            OnPlug = false;
            Cable = null;
        }

        internal void Buzz(float strength)
        {
            if (_haptics != null)
                _haptics.SendHapticImpulse(strength, 0.03f);
        }

        internal void ShowBeam(Material material, float length, Color color, float viewScale)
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

        internal void HideBeam()
        {
            if (_beam != null)
                _beam.gameObject.SetActive(false);
        }
    }
}
