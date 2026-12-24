using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Objects
{
    // The hands of the body that stays behind while the player is a vehicle. The real ones go along with the vehicle, so
    // this moves what they held, until they are back and take it again if they are still closed.
    // Before a mirror shows it.
    [DefaultExecutionOrder(205)]
    public class OwnHands : MonoBehaviour
    {
        class Hold
        {
            public XRGrabInteractable Object;
            public Transform Transform;
            public Rigidbody Body;
            public RigidbodyInterpolation Interpolation;
            public NearFarInteractor First;
            public NearFarInteractor Second;
            // Seen from the hands.
            public Pose Grip;
        }

        [SerializeField] PlayerRig _rig;
        [SerializeField] NearFarInteractor[] _hands;

        readonly List<Hold> _holds = new List<Hold>();

        void OnEnable()
        {
            _rig.LeavingBody += Keep;
            _rig.LeftVehicle += LetGo;
            Application.onBeforeRender += Move;
        }

        void OnDisable()
        {
            _rig.LeavingBody -= Keep;
            _rig.LeftVehicle -= LetGo;
            Application.onBeforeRender -= Move;
            LetGo(false);
        }

        void Keep()
        {
            foreach (NearFarInteractor hand in _hands)
            {
                foreach (IXRSelectInteractable selected in hand.interactablesSelected)
                {
                    if (selected is XRGrabInteractable held && held.TryGetComponent(out Grabbable _) && !Holds(held))
                        _holds.Add(Grip(held));
                }
            }
            foreach (Hold hold in _holds)
            {
                hold.Object.enabled = false;
                hold.Interpolation = hold.Body.interpolation;
                hold.Body.interpolation = RigidbodyInterpolation.None;
                _rig.StillHeld.Add(hold.Transform);
            }
        }

        bool Holds(XRGrabInteractable held)
        {
            foreach (Hold hold in _holds)
            {
                if (hold.Object == held)
                    return true;
            }
            return false;
        }

        static Hold Grip(XRGrabInteractable held)
        {
            var hold = new Hold { Object = held, Transform = held.transform, Body = held.GetComponent<Rigidbody>() };
            foreach (IXRSelectInteractor holder in held.interactorsSelecting)
            {
                if (!(holder is NearFarInteractor hand))
                    continue;
                if (hold.First == null)
                    hold.First = hand;
                else
                    hold.Second = hand;
            }
            // Where the hands want it. It may be a little behind them.
            Pose at = held.GetTargetPose();
            Pose hands = Between(PoseOf(hold.First), hold.Second != null ? PoseOf(hold.Second) : null);
            Quaternion toHands = Quaternion.Inverse(hands.rotation);
            hold.Grip = new Pose(toHands * (at.position - hands.position), toHands * at.rotation);
            return hold;
        }

        static Pose PoseOf(Component hand) => new Pose(hand.transform.position, hand.transform.rotation);

        // Held with both hands, something points from the first one to the second.
        internal static Pose Between(Pose first, Pose? second)
        {
            if (!second.HasValue)
                return first;
            Vector3 way = second.Value.position - first.position;
            return way.sqrMagnitude > 1e-6f ? new Pose(first.position, Quaternion.LookRotation(way, first.rotation * Vector3.up)) : first;
        }

        void LateUpdate() => Move();

        // The hands get their latest pose just before the picture is drawn, and nothing may come loose from them.
        [BeforeRenderOrder(1000)]
        void Move()
        {
            if (!_rig.OwnPlace.HasValue)
                return;
            foreach (Hold hold in _holds)
            {
                if (hold.Object == null)
                    continue;
                hold.Body.isKinematic = true;
                Pose hands = Between(_rig.AtOwnPlace(hold.First.transform), hold.Second != null ? _rig.AtOwnPlace(hold.Second.transform) : null);
                hold.Transform.SetPositionAndRotation(hands.position + hands.rotation * hold.Grip.position, hands.rotation * hold.Grip.rotation);
            }
        }

        void LetGo(bool backInBody)
        {
            foreach (Hold hold in _holds)
            {
                if (hold.Object == null)
                    continue;
                hold.Object.enabled = true;
                hold.Body.interpolation = hold.Interpolation;
                hold.Body.isKinematic = !ObjectRules.Simulate;
                if (!backInBody)
                    continue;
                Take(hold.First, hold.Object);
                Take(hold.Second, hold.Object);
            }
            _holds.Clear();
            _rig.StillHeld.Clear();
        }

        static void Take(NearFarInteractor hand, XRGrabInteractable held)
        {
            if (hand != null && hand.isActiveAndEnabled && hand.selectInput.ReadIsPerformed())
                hand.interactionManager.SelectEnter((IXRSelectInteractor)hand, held);
        }
    }
}
