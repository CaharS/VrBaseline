using System;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class ConsumerSettings
    {
        [Tooltip("What it uses up.")]
        [Word(WordKind.Resource)] public string kind = "energy";
        [Tooltip("How much every use takes.")]
        public float perUse = 1f;
        [Tooltip("How much it takes each second while it is on.")]
        public float perSecond;
        [Tooltip("The part that holds the resource. None looks in the whole object.")]
        [Word(WordKind.Part)] public string source = "";
    }
}
