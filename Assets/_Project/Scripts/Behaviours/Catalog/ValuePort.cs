using System;

namespace VrBaseline.Behaviours.Catalog
{
    public sealed class ValuePort
    {
        public event Action<float> Changed;

        public float Value { get; private set; }

        public void Set(float value)
        {
            if (value == Value)
                return;
            Value = value;
            Changed?.Invoke(value);
        }

        public void Set(bool value) => Set(value ? 1f : 0f);
    }
}
