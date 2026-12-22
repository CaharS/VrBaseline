using System;
using UnityEngine;

namespace VrBaseline.Experiences
{
    // Where the player starts and returns to.
    [Serializable]
    public class SpawnData
    {
        public Vector3 position;
        // Degrees around the vertical axis; 0 looks along +Z.
        public float facing;
        // Below this the player is brought back.
        public float resetHeight = -20f;
    }
}
