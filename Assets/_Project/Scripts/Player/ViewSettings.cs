using System;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Player
{
    // Field names are part of the experience data format: never rename without a migration.
    [Serializable]
    public class ViewSettings
    {
        public ViewEdges edges;
        [Range(0f, 1f), Step(0.1f)] public float edgeStrength = 0.6f;
        public ViewFilter filter;
        [Range(0f, 1f), Step(0.1f)] public float filterStrength = 1f;
        // How filters look, whoever turns them on. The size of one pixel is in degrees.
        [Range(0.2f, 4f), Step(0.1f)] public float pixelSize = 0.8f;
        [Range(0f, 360f), Step(15f)] public float hueDegrees = 120f;
        // Slow enough for anyone who is sensitive to flicker.
        [Range(5f, 90f), Step(5f)] public float hueDegreesPerSecond = 30f;
        // What X-ray finds. None finds everything that has a tag.
        public string[] xrayTags = Array.Empty<string>();
    }
}
