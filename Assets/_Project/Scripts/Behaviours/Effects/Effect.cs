using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    public abstract class Effect : MonoBehaviour, IPortProvider
    {
        public abstract void Play(EventSignal signal);

        public virtual void CollectPorts(PortMap ports) => ports.Input("play", Play, PlayLabel);

        // What playing it is called on a rule card; null when rules have another word for it.
        protected abstract string PlayLabel { get; }
    }
}
