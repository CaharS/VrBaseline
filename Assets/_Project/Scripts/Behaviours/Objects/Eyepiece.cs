using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Goggles, glasses or binoculars. What is at the player's eyes is known by the EyeSocket there.
    [CatalogBehaviour("eyepiece", typeof(EyepieceSettings), Description = "Hold it to your eyes to see through it, like binoculars or night goggles.", Needs = new[] { "grabbable" })]
    public class Eyepiece : MonoBehaviour, ICatalogBehaviour, IPortProvider
    {
        readonly EventPort _on = new EventPort();
        readonly EventPort _off = new EventPort();
        readonly ValuePort _used = new ValuePort();
        Renderer[] _renderers;

        public EyepieceSettings Settings { get; private set; } = new EyepieceSettings();

        public void Configure(object settings) => Settings = (EyepieceSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Output("on", _on, "is put to the eyes");
            ports.Output("off", _off, "is taken off the eyes");
            ports.Output("used", _used, "is at the eyes", true);
        }

        // Nobody sees the thing they look through.
        internal void Use(bool used)
        {
            if (_renderers == null)
                _renderers = GetComponentsInChildren<Renderer>(true);
            foreach (Renderer part in _renderers)
            {
                if (part != null)
                    part.forceRenderingOff = used;
            }
            _used.Set(used);
            (used ? _on : _off).Raise(new EventSignal(gameObject, transform.position));
        }
    }
}
