using UnityEngine;

namespace VrBaseline.Player
{
    // Through a wide lens the picture moves less than the head that turns, which feels as if turning were held back. The
    // player looks that much further to make up for it. Only for vehicles: their player has no hands that would be
    // somewhere else than they feel.
    public struct WideLook
    {
        const float Steepest = 88f;

        // Goes on past half a turn, where it would jump otherwise.
        float _aside;

        // To be put before the turn of the head, which is as seen from the way ahead.
        public Quaternion Further(Quaternion head, float zoom)
        {
            Vector3 look = head * Vector3.forward;
            float down = -Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg;
            _aside += Mathf.DeltaAngle(_aside, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
            if (zoom >= 1f)
                return Quaternion.identity;
            return Quaternion.Euler(Mathf.Clamp(down / zoom, -Steepest, Steepest), _aside / zoom, 0f)
                * Quaternion.Inverse(Quaternion.Euler(down, _aside, 0f));
        }
    }
}
