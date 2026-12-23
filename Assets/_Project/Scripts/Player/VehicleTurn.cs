using UnityEngine;

namespace VrBaseline.Player
{
    // How the player's view follows a vehicle that turns, the way the experience lets players turn: along with it, in
    // steps, or not at all.
    public struct VehicleTurn
    {
        // Slower than this, in degrees per second, it goes straight.
        const float Straight = 6f;
        const float StraightTime = 0.35f;
        const float Close = 2f;

        // How far the view is behind the vehicle, in degrees.
        float _behind;
        float _straightFor;

        // Degrees the view has to turn now that the vehicle has turned this much.
        public float Follow(TurnMode mode, float step, float turned, float deltaTime)
        {
            if (mode == TurnMode.Off)
            {
                _behind = 0f;
                return 0f;
            }
            if (mode == TurnMode.Smooth)
                return CatchUp(turned);

            _behind += turned;
            // Half a step ahead of the vehicle afterwards, so on the whole the view points where it goes.
            if (Mathf.Abs(_behind) > step * 0.5f)
            {
                float turn = Mathf.Sign(_behind) * step;
                _behind -= turn;
                return turn;
            }
            _straightFor = Mathf.Abs(turned) < Straight * deltaTime ? _straightFor + deltaTime : 0f;
            return _straightFor > StraightTime && Mathf.Abs(_behind) > Close ? CatchUp(0f) : 0f;
        }

        public float CatchUp(float turned)
        {
            float turn = _behind + turned;
            _behind = 0f;
            return turn;
        }
    }
}
