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

        // Far enough below that arriving there does not count as having fallen out.
        const float LeastDepth = 5f;

        public void MoveTo(Vector3 place, float degrees)
        {
            position = new Vector3(Round(place.x), Round(place.y), Round(place.z));
            facing = degrees;
            ReachDownTo(position.y);
        }

        // Whoever falls to this height is not brought back before they are there.
        public void ReachDownTo(float height) => resetHeight = Mathf.Min(resetHeight, Round(height - LeastDepth));

        public bool ReachesDownTo(float height) => resetHeight <= Round(height - LeastDepth);

        static float Round(float metres) => Mathf.Round(metres * 1000f) / 1000f;
    }
}
