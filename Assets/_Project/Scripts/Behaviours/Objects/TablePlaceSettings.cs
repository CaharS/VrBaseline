using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class TablePlaceSettings
    {
        [Tooltip("How far a seat may go up or down for it, in metres.")]
        [Range(0f, 0.5f)] public float upLimit = 0.2f;
        [Tooltip("How far a seat may go ahead or back for it, in metres.")]
        [Range(0f, 0.8f)] public float aheadLimit = 0.3f;
    }
}
