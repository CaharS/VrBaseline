using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class SpawnerSettings
    {
        [Tooltip("What it creates.")]
        [TemplateId] public string template = "";
        [Tooltip("How fast it shoots them out, in metres per second. 0 only puts them there.")]
        [Range(0f, 60f)] public float speed;
        [Tooltip("When there are more, the oldest one disappears.")]
        [Range(1, 50)] public int maxAlive = 10;
        [Tooltip("Seconds until it can create the next one.")]
        [Range(0f, 10f)] public float cooldown;
    }
}
