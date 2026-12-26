using UnityEngine;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Effects
{
    // Shows or hides its whole object. Links that drive it must live on another object, since a hidden
    // object's own links are off.
    [CatalogBehaviour("visibility", typeof(VisibilitySettings), Description = "Can be shown and hidden.")]
    public class VisibilityEffect : Effect, ICatalogBehaviour
    {
        VisibilitySettings _settings = new VisibilitySettings();
        bool _started;

        public void Configure(object settings) => _settings = (VisibilitySettings)settings;

        void Start()
        {
            // Told what to do before it woke up.
            if (_started)
                return;
            _started = true;
            if (!_settings.visibleAtStart)
                gameObject.SetActive(false);
        }

        protected override string PlayLabel => null;

        public override void Play(EventSignal signal) => Show(!gameObject.activeSelf);

        public override void CollectPorts(PortMap ports)
        {
            base.CollectPorts(ports);
            ports.Input("show", (EventSignal signal) => Show(true));
            ports.Input("hide", (EventSignal signal) => Show(false));
            ports.Input("visible", OnVisible, isSwitch: true, wire: "is there");
        }

        // The first value arrives while links connect; before Start the setting decides.
        void OnVisible(float value)
        {
            if (_started)
                Show(value > 0.5f);
        }

        public void Show(bool visible)
        {
            _started = true;
            gameObject.SetActive(visible);
        }
    }
}
