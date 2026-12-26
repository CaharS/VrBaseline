using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;

namespace VrBaseline.Experiences.Rules
{
    public class ConditionData : RuleStep
    {
        public ConditionKind kind;
        [InspectorName("Is")] public Comparison comparison;
        [Step(1f)] public float number = 1f;
        [Tooltip("Compares with another number of the game instead.")]
        [InspectorName("Or another number")] [Word(WordKind.Value)] public string than = "";
        [Tooltip("How many times out of a hundred.")]
        [InspectorName("Percent")] [Range(0f, 100f), Step(5f)] public float chance = 50f;
    }
}
