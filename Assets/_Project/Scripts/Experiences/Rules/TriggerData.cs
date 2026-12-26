using UnityEngine;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Experiences.Rules
{
    public class TriggerData : RuleStep
    {
        public TriggerKind kind;
        [Tooltip("Only when it was one of these. \"player\" is a hand or the body.")]
        [InspectorName("By")] public string[] tags = { TagFilter.AnyTag };
        [Tooltip("Seconds from one time to the next.")]
        [Min(0.1f), Step(0.5f)] public float seconds = 5f;
        [InspectorName("Gets")] public Comparison comparison;
        [Step(1f)] public float number = 1f;
    }
}
