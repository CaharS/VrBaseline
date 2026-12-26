using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // One hand used as an editing tool, whether it holds a controller or the mouse: what it presses and what it
    // points at.
    public abstract class EditHand
    {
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

        // Null for the mouse, which cannot take hold of space.
        public abstract Transform Controller { get; }
        // Carries what it holds. The ray only aims.
        public abstract Pose Pose { get; }
        public abstract Ray Ray { get; }
        public virtual Vector2 Stick => Vector2.zero;
        // Reaches things by being near them as well.
        public virtual bool CanTouch => false;
        // How far beside a handle it still takes hold of it, for one that shakes as much as a hand in the air.
        public virtual float Shakes => 1f;
        // Not while it is needed elsewhere.
        public virtual bool Points => true;
        // The trigger adds to the selection, also when the tools do not pick several.
        public virtual bool Adds => false;
        // What the player calls it.
        public virtual string TriggerName => "Trigger";
        public bool GripPressed { get; private set; }
        public bool GripHeld { get; private set; }
        public bool TriggerPressed { get; private set; }
        public bool TriggerHeld { get; private set; }

        // Once a frame. Compared here because the input system forgets a press that arrives between two frames.
        internal void Read()
        {
            Read(out bool grip, out bool trigger);
            GripPressed = grip && !GripHeld;
            GripHeld = grip;
            TriggerPressed = trigger && !TriggerHeld;
            TriggerHeld = trigger;
        }

        protected abstract void Read(out bool grip, out bool trigger);

        internal void ClearTarget()
        {
            Target = null;
            TargetCollider = null;
            Handle = -1;
            Touches = false;
            OnPlug = false;
            Cable = null;
        }

        internal virtual void Buzz(float strength)
        {
        }

        internal virtual void ShowBeam(Material material, float length, Color color, float viewScale)
        {
        }

        internal virtual void HideBeam()
        {
        }
    }
}
