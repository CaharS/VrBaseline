using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // The trigger works the object while it is held. What happens is decided by links.
    [CatalogBehaviour("usable", typeof(UsableSettings), Description = "The trigger switches it on while it is held.",
        Needs = new[] { "grabbable", "mechanism" })]
    public class Usable : MonoBehaviour, ICatalogBehaviour, IWholeBehaviour, IPortProvider
    {
        readonly EventPort _used = new EventPort();
        readonly EventPort _stopped = new EventPort();
        readonly ValuePort _on = new ValuePort();

        UsableSettings _settings = new UsableSettings();
        XRBaseInteractable _interactable;

        public void Configure(object settings) => _settings = (UsableSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Output("used", _used, "is used");
            ports.Output("stopped", _stopped, "is not used any more");
            ports.Output("on", _on, "is on", true);
        }

        void Awake()
        {
            _interactable = GetComponent<XRBaseInteractable>();
            if (_interactable == null)
                Debug.LogWarning("Usable needs a grabbable object: " + name, this);
        }

        void OnEnable()
        {
            if (_interactable == null)
                return;
            _interactable.activated.AddListener(OnActivated);
            _interactable.deactivated.AddListener(OnDeactivated);
            _interactable.selectExited.AddListener(OnReleased);
        }

        void OnDisable()
        {
            if (_interactable == null)
                return;
            _interactable.activated.RemoveListener(OnActivated);
            _interactable.deactivated.RemoveListener(OnDeactivated);
            _interactable.selectExited.RemoveListener(OnReleased);
        }

        void OnActivated(ActivateEventArgs args) =>
            Switch(_settings.mode == UseMode.Hold || _on.Value == 0f);

        void OnDeactivated(DeactivateEventArgs args)
        {
            if (_settings.mode == UseMode.Hold)
                Switch(false);
        }

        // A toggled flashlight stays on when put down; a held trigger does not outlive the grip.
        void OnReleased(SelectExitEventArgs args)
        {
            if (_settings.mode == UseMode.Hold && !_interactable.isSelected)
                Switch(false);
        }

        void Switch(bool on)
        {
            if (on == _on.Value > 0f)
                return;
            _on.Set(on);
            (on ? _used : _stopped).Raise(new EventSignal(gameObject, transform.position));
        }
    }
}
