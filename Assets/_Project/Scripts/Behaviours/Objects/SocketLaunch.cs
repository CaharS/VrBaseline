using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Behaviours.Objects
{
    // Throws out what sits in the socket on the same object: a bow with real arrows, a catapult.
    [CatalogBehaviour("socket-launch", typeof(SocketLaunchSettings), Description = "Shoots out what sits in its socket.",
        Needs = new[] { "socket" })]
    public class SocketLaunch : MonoBehaviour, ICatalogBehaviour, IPortProvider
    {
        // A bowstring that was barely touched shoots nothing; the arrow stays on it.
        const float MinPower = 0.1f;
        // Until then the socket would catch what it just threw.
        const float SocketRest = 0.5f;

        readonly EventPort _fired = new EventPort();

        SocketLaunchSettings _settings = new SocketLaunchSettings();
        Socket _socket;
        Rigidbody _thrown;
        Vector3 _velocity;
        int _thrownFrame;
        float _socketReadyTime;
        float _power = 1f;

        public void Configure(object settings) => _settings = (SocketLaunchSettings)settings;

        public void CollectPorts(PortMap ports)
        {
            ports.Input("fire", Fire, "shoots");
            ports.Input("power", value => _power = Mathf.Clamp01(value), wire: "its force, 0 to 1");
            ports.Output("fired", _fired, "has shot", true);
        }

        void Awake()
        {
            _socket = GetComponent<Socket>();
            if (_socket == null)
                Debug.LogWarning("Socket launch needs a socket on the same object: " + name, this);
        }

        void Fire(EventSignal signal)
        {
            if (_socket == null || !_socket.hasSelection || _power < MinPower)
                return;
            IXRSelectInteractable content = _socket.interactablesSelected[0];
            if (!content.transform.TryGetComponent(out _thrown))
                return;
            _velocity = transform.forward * (_settings.speed * _power);
            _thrownFrame = Time.frameCount;
            _socketReadyTime = Time.time + SocketRest;
            _socket.socketActive = false;
            _socket.interactionManager.SelectExit((IXRSelectInteractor)_socket, content);
            _fired.Raise(new EventSignal(_thrown.gameObject, transform.position));
        }

        void Update()
        {
            // XRI sets the velocity of a released object at the end of the frame it was released in.
            if (_thrown != null && Time.frameCount > _thrownFrame)
            {
                _thrown.linearVelocity = _velocity;
                _thrown.angularVelocity = Vector3.zero;
                _thrown = null;
            }
            if (_socket != null && !_socket.socketActive && Time.time >= _socketReadyTime)
                _socket.socketActive = true;
        }
    }
}
