using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class SocketLaunchSettings
    {
        [Tooltip("In metres per second.")]
        [Range(0f, 60f)] public float speed = 20f;
    }
}
