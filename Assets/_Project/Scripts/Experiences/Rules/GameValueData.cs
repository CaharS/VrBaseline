using UnityEngine;

namespace VrBaseline.Experiences.Rules
{
    // One of the experience's own numbers. Every game begins with the same one.
    public class GameValueData
    {
        [Tooltip("What it is at the beginning of every game.")]
        public float start;
    }
}
