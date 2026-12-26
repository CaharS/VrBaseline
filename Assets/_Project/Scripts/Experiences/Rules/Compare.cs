using UnityEngine;

namespace VrBaseline.Experiences.Rules
{
    static class Compare
    {
        // Numbers that went through scales and seconds are never exactly the same.
        const float Same = 0.001f;

        public static bool Holds(Comparison comparison, float a, float b)
        {
            switch (comparison)
            {
                case Comparison.AtLeast:
                    return a >= b - Same;
                case Comparison.AtMost:
                    return a <= b + Same;
                case Comparison.Above:
                    return a > b + Same;
                case Comparison.Below:
                    return a < b - Same;
                case Comparison.IsNot:
                    return Mathf.Abs(a - b) > Same;
                default:
                    return Mathf.Abs(a - b) <= Same;
            }
        }
    }
}
