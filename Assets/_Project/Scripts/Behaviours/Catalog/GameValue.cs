using System;

namespace VrBaseline.Behaviours.Catalog
{
    // One of the experience's own numbers, such as the score, the lives or a clock.
    public sealed class GameValue
    {
        public event Action<float> Changed;

        public float Value { get; private set; }

        // Added every second. Counting down ends at 0.
        public float PerSecond { get; set; }

        public void Set(float value)
        {
            if (value == Value)
                return;
            Value = value;
            Changed?.Invoke(value);
        }

        internal void Tick(float seconds)
        {
            if (PerSecond == 0f)
                return;
            float next = Value + PerSecond * seconds;
            if (PerSecond < 0f && next <= 0f)
            {
                PerSecond = 0f;
                next = 0f;
            }
            Set(next);
        }
    }
}
