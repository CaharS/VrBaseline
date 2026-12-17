using UnityEngine;

namespace VrBaseline.Behaviours.Effects
{
    public abstract class Effect : MonoBehaviour
    {
        public abstract void Play(Vector3 position);
    }
}
