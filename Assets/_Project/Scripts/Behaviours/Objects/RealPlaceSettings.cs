using System;
using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class RealPlaceSettings
    {
        [Tooltip("What it stands for. The player adds these in the hub.")]
        public RealThingKind what = RealThingKind.Pole;
        [Tooltip("How far the player may be moved so that both are in the same place, in metres.")]
        [Range(0.2f, 3f)] public float reach = 1.5f;
    }
}
