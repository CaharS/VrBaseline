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
        public ConverterInput input = ConverterInput.Object;
        public string[] inputTags = { TagFilter.AnyTag };
        public bool consumeInput = true;
        // How a consumed object disappears, and where to when it takes time.
        public ConverterIntake intake = ConverterIntake.Vanish;
        [Range(0.05f, 5f)] public float intakeTime = 0.6f;
        public Vector3 intakePosition;
        public string inputKind = "";
        public float inputAmount = 1f;
        // Optional: the child part holding the input resource.
        public string inputPart = "";

        [Range(0f, 60f)] public float duration = 1f;

        [TemplateId] public string outputTemplate = "";
        public Vector3 outputPosition = new Vector3(0f, 0.3f, 0f);
        public string outputKind = "";
        public float outputAmount = 1f;
        // Optional: the child part receiving the output resource.
        public string outputPart = "";

        public void Scale(float factor)
        {
            intakePosition *= factor;
            outputPosition *= factor;
        }
    }
}
