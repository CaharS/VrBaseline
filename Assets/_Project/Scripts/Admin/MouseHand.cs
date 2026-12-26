using UnityEngine;
using UnityEngine.InputSystem;
using VrBaseline.Authoring;

namespace VrBaseline.Admin
{
    // The mouse as an editing tool. A click is the trigger. Dragging a thing is the grip: it slides over the ground,
    // with Shift goes up and down, and turns with the wheel.
    public sealed class MouseHand : EditHand
    {
        enum Press
        {
            None,
            // On a thing: a click, or the beginning of a drag.
            Waits,
            Click,
            Trigger,
            Carries,
        }

        const float DragPixels = 5f;
        const float TurnStep = 15f;

        readonly MonitorView _view;
        readonly MousePointer _pointer;
        readonly EditTools _tools;
        readonly MouseCarry _carry = new MouseCarry();
        Press _press;
        bool _down;
        Vector2 _pressedAt;
        Ray _pressRay;
        Ray _ray;
        // A touchpad scrolls in small pieces.
        float _wheel;

        public MouseHand(MonitorView view, MousePointer pointer, EditTools tools)
        {
            _view = view;
            _pointer = pointer;
            _tools = tools;
        }

        // While the camera moves it is not a tool.
        public bool MovesCamera { get; set; }
        public bool IsCarrying => _press == Press.Carries;

        public override Transform Controller => null;
        public override Pose Pose => new Pose(_carry.Point, Quaternion.Euler(0f, _carry.Turn, 0f));
        // A thing is taken where it was pressed, however far the mouse had to go to make it a drag.
        public override Ray Ray => _press == Press.None || _press == Press.Trigger ? _ray : _pressRay;
        // On a desk. Between the handles there is room to take the thing itself.
        public override float Shakes => 0.55f;
        public override bool Points => !_pointer.PointsAtPanel && !MovesCamera;
        public override bool Adds => Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;
        public override string TriggerName => "Click";

        protected override void Read(out bool grip, out bool trigger)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                _press = Press.None;
                grip = trigger = false;
                return;
            }
            _ray = _view.Camera.ScreenPointToRay(_pointer.Position);
            bool down = mouse.leftButton.isPressed;
            bool pressed = down && !_down;
            _down = down;
            if (_press == Press.Click)
                _press = Press.None;
            if (pressed && Points)
            {
                bool onThing = Target != null && Handle < 0 && !OnPlug && Cable == null;
                _press = onThing && !_tools.SelectsSeveral && !_tools.IsPicking && !Adds ? Press.Waits : Press.Trigger;
                _pressedAt = _pointer.Position;
                _pressRay = _ray;
            }
            else if (!down)
            {
                _press = _press == Press.Waits ? Press.Click : Press.None;
            }
            else if (_press == Press.Waits && (_pointer.Position - _pressedAt).magnitude > DragPixels)
            {
                _press = Press.Carries;
                _carry.Begin(_pressRay, Distance);
                _wheel = 0f;
            }
            if (_press == Press.Carries)
            {
                _wheel += Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f);
                int steps = (int)_wheel;
                _wheel -= steps;
                _carry.Move(_ray, Keyboard.current != null && Keyboard.current.shiftKey.isPressed, steps * TurnStep);
            }
            grip = _press == Press.Carries;
            trigger = _press == Press.Trigger || _press == Press.Click;
        }
    }
}
