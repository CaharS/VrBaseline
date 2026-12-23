using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // The reflecting surface faces ahead and has the middle of the object in its middle.
    [Serializable]
    public class MirrorSettings : IScaledSettings
    {
        [Tooltip("How wide the picture is, in metres.")]
        [Range(0.1f, 10f)] public float width = 1f;
        [Tooltip("How high the picture is, in metres.")]
        [Range(0.1f, 10f)] public float height = 2f;
        [Tooltip("How far in front of the object's middle the picture lies, in metres. Anything further ahead covers it.")]
        [Range(0f, 1f)] public float front = 0.03f;

        public void Scale(float factor)
        {
            width *= factor;
            height *= factor;
            front *= factor;
        }
    }
}
