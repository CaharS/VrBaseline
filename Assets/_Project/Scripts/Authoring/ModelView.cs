using UnityEngine;

namespace VrBaseline.Authoring
{
    // Looking at an experience as a model: not the world shrinks but the player grows, so nothing in the
    // experience changes. Scale 10 makes ten metres look like one.
    public static class ModelView
    {
        public const float StartScale = 10f;
        public const float SmallestScale = 1.5f;
        public const float LargestScale = 100f;
        // Where the model's middle seems to be, in metres from the eyes.
        const float Ahead = 0.55f;
        const float Below = 0.75f;

        // Head in the rig's own space. The rig is upright.
        public static Vector3 RigPosition(Vector3 focus, Quaternion rig, Vector3 head, Vector3 look, float scale) =>
            focus + (Vector3.up * Below - Flat(look) * Ahead) * scale - rig * head * scale;

        // The place in front of the player that RigPosition would have put there.
        public static Vector3 Focus(Vector3 head, Vector3 look, float scale) =>
            head + (Flat(look) * Ahead - Vector3.up * Below) * scale;

        // Moves, turns and scales the rig so that both hands stay on the points in the world they hold.
        public static Pose Hold(Pose rig, Vector3 hand, Vector3 otherHand, Vector3 held, Vector3 otherHeld, ref float scale)
        {
            Vector3 now = otherHand - hand;
            Vector3 wanted = otherHeld - held;
            float factor = wanted.magnitude / Mathf.Max(now.magnitude, 0.01f * scale);
            float newScale = Mathf.Clamp(scale * factor, SmallestScale, LargestScale);
            factor = newScale / scale;
            scale = newScale;

            now.y = wanted.y = 0f;
            Quaternion turn = now.sqrMagnitude > 1e-6f && wanted.sqrMagnitude > 1e-6f
                ? Quaternion.AngleAxis(Vector3.SignedAngle(now, wanted, Vector3.up), Vector3.up)
                : Quaternion.identity;
            Vector3 middle = (hand + otherHand) * 0.5f;
            Vector3 heldMiddle = (held + otherHeld) * 0.5f;
            return new Pose(heldMiddle + turn * (rig.position - middle) * factor, turn * rig.rotation);
        }

        static Vector3 Flat(Vector3 look)
        {
            look.y = 0f;
            return look.sqrMagnitude > 1e-4f ? look.normalized : Vector3.forward;
        }
    }
}
