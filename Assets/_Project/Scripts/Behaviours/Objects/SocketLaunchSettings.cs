using System;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    [Serializable]
    public class SocketLaunchSettings
    {
        // Speed along the socket's forward direction; the "power" input scales it.
        [Range(0f, 60f)] public float speed = 20f;
    }
}
