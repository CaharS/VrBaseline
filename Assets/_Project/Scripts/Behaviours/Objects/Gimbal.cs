using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    // The camera below a drone. It stays level and softly follows the way ahead. While a trigger is held, the stick that
    // turns the drone aims the camera away from there instead, and a tap on the trigger brings it back.
    internal class Gimbal
    {
        const float Softness = 0.2f;
        // In degrees per second.
        const float TurnSpeed = 90f;
        const float TiltSpeed = 60f;
        const float ReturnSpeed = 180f;
        // Straight down, and above the horizon.
        const float Lowest = 90f;
        const float Highest = -45f;
        const float TapTime = 0.3f;

        bool _held;
        bool _takesStick;
        bool _moved;
        bool _returns;
        float _heldFor;
        Vector2 _stick;
        // Down and to the right of the way ahead, in degrees.
        Vector2 _aim;
        // Down, and around in the world.
        Vector2 _looks;

        public Quaternion Rotation => Quaternion.Euler(_looks.x, _looks.y, 0f);

        // True while the stick is the camera's. It keeps it until the stick is let go, so the drone does not start to turn
        // when the trigger comes up first.
        public bool Take(Vector2 stick, bool held)
        {
            _takesStick = held || _takesStick && stick != Vector2.zero;
            _stick = _takesStick ? stick : Vector2.zero;
            if (held && !_held)
            {
                _heldFor = 0f;
                _moved = false;
            }
            if (_stick != Vector2.zero)
            {
                _moved = true;
                _returns = false;
            }
            else if (_held && !held && !_moved && _heldFor < TapTime)
                _returns = true;
            _held = held;
            return _takesStick;
        }

        // Ahead: around in the world, in degrees.
        public void Follow(float ahead, float deltaTime)
        {
            _heldFor += deltaTime;
            if (_returns)
                _aim = Vector2.MoveTowards(_aim, Vector2.zero, ReturnSpeed * deltaTime);
            _aim.x = Mathf.Clamp(_aim.x - Finer(_stick.y) * TiltSpeed * deltaTime, Highest, Lowest);
            _aim.y = Mathf.DeltaAngle(0f, _aim.y + Finer(_stick.x) * TurnSpeed * deltaTime);
            float soft = 1f - Mathf.Exp(-deltaTime / Softness);
            _looks = new Vector2(Mathf.Lerp(_looks.x, _aim.x, soft), Mathf.LerpAngle(_looks.y, ahead + _aim.y, soft));
        }

        // At once back to the way ahead.
        public void Reset(float ahead)
        {
            _aim = _stick = Vector2.zero;
            _takesStick = _held = _returns = false;
            _looks = new Vector2(0f, ahead);
        }

        static float Finer(float value) => value * Mathf.Abs(value);
    }
}
