using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    [Serializable]
    public class ConfettiSettings
    {
        public bool moveToTrigger;
        [Range(10, 200)] public int count = 80;
        [Range(0.5f, 10f)] public float speed = 3.5f;
    }
}
