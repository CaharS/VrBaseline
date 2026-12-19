using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class SpawnerSettings
    {
        [TemplateId] public string template = "";
        // Speed along the spawner's forward direction; the "power" input scales it.
        [Range(0f, 60f)] public float speed;
        [Range(1, 50)] public int maxAlive = 10;
        [Range(0f, 10f)] public float cooldown;
    }
}
