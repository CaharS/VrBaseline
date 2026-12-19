using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    // What travels along an event link: the object that caused it (may be null) and where.
    public readonly struct EventSignal
    {
        public EventSignal(GameObject source, Vector3 position)
        {
            Source = source;
            Position = position;
        }

        public GameObject Source { get; }
        public Vector3 Position { get; }
    }
}
