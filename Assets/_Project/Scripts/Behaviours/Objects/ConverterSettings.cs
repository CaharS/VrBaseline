using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Behaviours.Filters;

namespace VrBaseline.Behaviours.Objects
{
    // A goes in, B comes out; the two need no relation. Every output that is filled in is produced.
    [Serializable]
    public class ConverterSettings : IScaledSettings
    {
        [Tooltip("Whether it takes an object or a resource.")]
        public ConverterInput input = ConverterInput.Object;
        [Tooltip("The objects it takes.")]
        public string[] inputTags = { TagFilter.AnyTag };
        [Tooltip("Off: the object is only looked at and stays.")]
        public bool consumeInput = true;
        [Tooltip("How the object disappears.")]
        public ConverterIntake intake = ConverterIntake.Vanish;
        [Tooltip("Seconds the object needs to disappear.")]
        [Range(0.05f, 5f)] public float intakeTime = 0.6f;
        [Tooltip("Where the object goes while it disappears, seen from here, in metres.")]
        public Vector3 intakePosition;
        [Tooltip("The resource it takes.")]
        [Word(WordKind.Resource)] public string inputKind = "";
        [Tooltip("How much of the resource it takes each time.")]
        public float inputAmount = 1f;
        [Tooltip("The part that holds the resource it takes. None looks in the whole object.")]
        [Word(WordKind.Part)] public string inputPart = "";

        [Tooltip("Seconds it works.")]
        [Range(0f, 60f)] public float duration = 1f;

        [Tooltip("The object that comes out. None when it only gives a resource.")]
        [TemplateId] public string outputTemplate = "";
        [Tooltip("Where the object comes out, seen from here, in metres.")]
        public Vector3 outputPosition = new Vector3(0f, 0.3f, 0f);
        [Tooltip("The resource that comes out. None when it only gives an object.")]
        [Word(WordKind.Resource)] public string outputKind = "";
        [Tooltip("How much of the resource comes out each time.")]
        public float outputAmount = 1f;
        [Tooltip("The part that gets the resource. None looks in the whole object.")]
        [Word(WordKind.Part)] public string outputPart = "";

        public void Scale(float factor)
        {
            intakePosition *= factor;
            outputPosition *= factor;
        }
    }
}
