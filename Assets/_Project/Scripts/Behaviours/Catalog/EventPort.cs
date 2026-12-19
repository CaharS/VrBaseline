using System;

namespace VrBaseline.Behaviours.Catalog
{
    public sealed class EventPort
    {
        public event Action<EventSignal> Raised;

        public void Raise(EventSignal signal) => Raised?.Invoke(signal);
    }
}
