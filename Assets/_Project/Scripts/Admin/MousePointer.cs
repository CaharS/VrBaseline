using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using VrBaseline.Player;

namespace VrBaseline.Admin
{
    // The mouse as what points at panels. For values that follow a hand it is one as well.
    public sealed class MousePointer : IPanelPointer
    {
        const float MetresPerPixel = 0.0018f;

        readonly Transform _hand;
        readonly List<RaycastResult> _hits = new List<RaycastResult>();
        PointerEventData _event;
        EventSystem _system;

        public MousePointer(Transform parent)
        {
            _hand = new GameObject("Mouse").transform;
            _hand.SetParent(parent, false);
        }

        public Transform PointingHand => _hand;
        public bool IsTurning { get; set; }
        public bool PointsAtPanel { get; private set; }
        public Vector2 Position { get; private set; }

        // There is nothing in a mouse that could.
        public void Buzz(float strength)
        {
        }

        // Once a frame, before anything asks.
        public void Update()
        {
            Position = Mouse.current.position.ReadValue();
            _hand.localPosition = Position * MetresPerPixel;
            EventSystem system = EventSystem.current;
            if (system == null)
                return;
            if (system != _system)
            {
                _system = system;
                _event = new PointerEventData(system);
            }
            _event.position = Position;
            _hits.Clear();
            system.RaycastAll(_event, _hits);
            PointsAtPanel = IsTurning || _hits.Count > 0;
        }
    }
}
