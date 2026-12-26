using UnityEngine;
using VrBaseline.Player;

namespace VrBaseline.Behaviours.Sensors
{
    // Whether nothing stands between an eye and what it looks at.
    static class Sight
    {
        // Looking ten times a second is enough; each sensor starts at another moment, so they take turns.
        public const float Interval = 0.1f;
        const int Turns = 7;
        static readonly RaycastHit[] s_Hits = new RaycastHit[16];
        static int s_Turn;

        public static float FirstLook() => Time.time + Interval * (s_Turn++ % Turns) / Turns;

        public static bool IsClear(Vector3 eye, Vector3 to, Transform eyeOwner, Transform target)
        {
            Vector3 way = to - eye;
            float distance = way.magnitude;
            if (distance < 1e-3f)
                return true;
            int count = Physics.RaycastNonAlloc(eye, way / distance, s_Hits, distance, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = s_Hits[i].transform;
                if (!Belongs(hit, eyeOwner) && !Belongs(hit, target))
                    return false;
            }
            return true;
        }

        static bool Belongs(Transform hit, Transform owner) => owner != null && (hit.IsChildOf(owner) || owner.IsChildOf(hit));
    }
}
