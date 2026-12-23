using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class RefillSettings
    {
        [Tooltip("What it puts in.")]
        [TemplateId] public string template = "";
        [Tooltip("Seconds an empty socket waits for the next one.")]
        [Range(0f, 10f)] public float delay = 0.4f;
        [Tooltip("When there are more, the oldest one that nobody holds disappears.")]
        [Range(1, 50)] public int maxAlive = 12;
    }
}
