using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class RefillSettings
    {
        [TemplateId] public string template = "";
        // Seconds an empty socket waits for the next one.
        [Range(0f, 10f)] public float delay = 0.4f;
        [Range(1, 50)] public int maxAlive = 12;
    }
}
