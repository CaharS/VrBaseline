using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Experiences.Rules
{
    public class ActionData : RuleStep
    {
        public ActionKind kind;
        public ValueChange change;
        [Step(1f)] public float number = 1f;
        [Tooltip("Takes the number from another number of the game instead.")]
        [InspectorName("Or as much as")] [Word(WordKind.Value)] public string from = "";
        [Tooltip("In seconds.")]
        [Min(0f), Step(0.5f)] public float seconds = 1f;
        // The place an object is moved to.
        public string to = "";
        public PushDirection direction;
        [Tooltip("In metres per second.")]
        [Range(0f, 30f)] public float speed = 5f;
        [Range(0f, 1f), Step(0.1f)] public float strength = 0.5f;
        [Tooltip("The words to show.")]
        public string text = "";
        [ColorUsage(false)] public Color color = Color.red;
        public ViewEdges edges = ViewEdges.Blood;
        public ViewFilter filter = ViewFilter.NightVision;
        [Tooltip("In seconds. At 0 it stays until another rule changes it.")]
        [Min(0f), Step(0.5f)] public float lasts = 3f;
    }
}
