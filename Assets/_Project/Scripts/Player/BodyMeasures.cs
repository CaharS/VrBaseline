using System;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // How large the player is, in centimetres. Theirs and not the experience's, so it is kept on this computer.
    [Serializable]
    public class BodyMeasures
    {
        // Standing height for each metre the eyes are above the floor.
        const float HeightPerEyes = 1.07f;
        // From wrist to wrist with the arms held out, for each metre the eyes are above the floor.
        const float UsualSpan = 0.87f;
        const float LongestSpan = 1.02f;

        [Tooltip("Guesses the size from how high the headset is.")]
        public bool automatic = true;
        [InspectorName("Height (cm)"), Range(90, 230), Step(1)] public int height = 171;
        [InspectorName("Arm length (cm)"), Range(25, 85), Step(1)] public int arm = 56;

        public float Eyes => height * 0.01f / HeightPerEyes;
        // From the shoulder joint to the wrist.
        public float Arm => arm * 0.01f;

        // From standing with the arms held out. Span: from wrist to wrist, in metres.
        public static BodyMeasures FromPose(float eyes, float span)
        {
            // Nobody has arms that long for their height: this player is sitting.
            if (span > eyes * LongestSpan)
                eyes = span / UsualSpan;
            float shoulders = 2f * BodyEstimate.HalfShoulders * eyes / BodyEstimate.UsualEyes;
            return Of(eyes, (span - shoulders) * 0.5f);
        }

        public static BodyMeasures Of(float eyes, float arm) => new BodyMeasures
        {
            automatic = false,
            height = Mathf.Clamp(Mathf.RoundToInt(eyes * HeightPerEyes * 100f), 90, 230),
            arm = Mathf.Clamp(Mathf.RoundToInt(arm * 100f), 25, 85),
        };
    }
}
