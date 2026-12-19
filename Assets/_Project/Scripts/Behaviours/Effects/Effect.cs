using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    public abstract class Effect : MonoBehaviour, IPortProvider
    {
        public abstract void Play(EventSignal signal);

        public virtual void CollectPorts(PortMap ports) => ports.Input("play", Play);
    }
}
