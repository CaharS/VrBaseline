using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // Belongs to the vehicle that stood nearest to it in the beginning, wherever that is by now. The trigger turns the
    // player into it, while the body they leave behind keeps holding this.
    [CatalogBehaviour("remote-control", typeof(RemoteControlSettings), Description = "While it is held, the trigger lets the player steer the vehicle that stood nearest to it. A stops.",
        Needs = new[] { "grabbable" })]
    // After everything that moves the rig.
    [DefaultExecutionOrder(210)]
    public class RemoteControl : MonoBehaviour, ICatalogBehaviour, IRemoteControl
    {
        static readonly List<RemoteControl> s_All = new List<RemoteControl>();

        RemoteControlSettings _settings = new RemoteControlSettings();
        VehicleBody _vehicle;
        Transform _transform;
        XRGrabInteractable _grab;
        Rigidbody _body;
        PlayerRig _rig;
        XRBaseInputInteractor _hand;
        // Seen from the hand.
        Pose _grip;
        bool _taken;

        public Transform Whole => _transform;

        public void Configure(object settings) => _settings = (RemoteControlSettings)settings;

        internal static bool IsFor(VehicleBody vehicle)
        {
            for (int i = 0; i < s_All.Count; i++)
            {
                if (s_All[i]._vehicle == vehicle)
                    return true;
            }
            return false;
        }

        void Awake()
        {
            _transform = transform;
            _grab = GetComponent<XRGrabInteractable>();
            _body = GetComponent<Rigidbody>();
            if (_grab == null)
                Debug.LogWarning("Remote control needs a grabbable object: " + name, this);
        }

        void OnEnable()
        {
            s_All.Add(this);
            if (_grab != null)
                _grab.activated.AddListener(OnActivated);
        }

        void OnDisable()
        {
            s_All.Remove(this);
            _taken = false;
            if (_grab != null)
                _grab.activated.RemoveListener(OnActivated);
        }

        // Nothing has moved yet.
        void Start() => FindVehicle();

        void FindVehicle()
        {
            _vehicle = null;
            float best = float.MaxValue;
            foreach (VehicleBody vehicle in VehicleBody.All)
            {
                float distance = (vehicle.transform.position - _transform.position).sqrMagnitude;
                if (distance >= best || !vehicle.HasTag(_settings.vehicleTag))
                    continue;
                best = distance;
                _vehicle = vehicle;
            }
        }

        void OnActivated(ActivateEventArgs args)
        {
            if (_vehicle == null)
                FindVehicle();
            _hand = args.interactorObject as XRBaseInputInteractor;
            _rig = _hand != null ? _hand.GetComponentInParent<PlayerRig>() : null;
            if (_vehicle != null && _rig != null)
                _rig.GetComponentInChildren<PlayerSeating>().Steer(_vehicle, this);
        }

        public void Take()
        {
            // Dropped while it got dark.
            if (!_grab.IsSelected(_hand))
                return;
            Transform hand = _hand.transform;
            Pose held = _grab.GetTargetPose();
            _grip = new Pose(hand.InverseTransformPoint(held.position), Quaternion.Inverse(hand.rotation) * held.rotation);
            // The real hand goes along with the vehicle.
            _grab.enabled = false;
            _taken = true;
        }

        public void LetGo(bool inHand)
        {
            if (!_taken)
                return;
            _taken = false;
            _grab.enabled = true;
            _body.isKinematic = !ObjectRules.Simulate;
            if (inHand && _hand != null && _hand.isActiveAndEnabled && _hand.selectInput.ReadIsPerformed())
                _grab.interactionManager.SelectEnter((IXRSelectInteractor)_hand, _grab);
        }

        void LateUpdate()
        {
            if (!_taken || !_rig.OwnPlace.HasValue)
                return;
            _body.isKinematic = true;
            Pose hand = _rig.AtOwnPlace(_hand.transform);
            _transform.SetPositionAndRotation(hand.position + hand.rotation * _grip.position, hand.rotation * _grip.rotation);
        }
    }
}
