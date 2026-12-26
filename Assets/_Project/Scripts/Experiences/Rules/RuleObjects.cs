using UnityEngine;
using VrBaseline.Behaviours.Effects;
using VrBaseline.Behaviours.Objects;
using VrBaseline.Player;

namespace VrBaseline.Experiences.Rules
{
    // What rules do to objects themselves, whatever behaviours those have.
    static class RuleObjects
    {
        static readonly int s_BaseColorId = Shader.PropertyToID("_BaseColor");
        static MaterialPropertyBlock s_Block;

        public static bool IsPlayer(GameObject source) =>
            source != null && (source.layer == PlayerRig.Layer || source.GetComponentInParent<PlayerRig>() != null);

        // The object that set a rule off. The signal comes from its body, or from one of its shapes when it has none.
        public static ExperienceObject Whole(GameObject source)
        {
            ExperienceObject whole = null;
            for (var node = source != null ? source.GetComponentInParent<ExperienceObject>(true) : null; node != null;)
            {
                whole = node;
                if (node.TryGetComponent(out Rigidbody _))
                    break;
                Transform parent = node.transform.parent;
                node = parent != null ? parent.GetComponentInParent<ExperienceObject>(true) : null;
            }
            return whole;
        }

        public static void Show(ExperienceObject target, bool visible)
        {
            if (!visible)
                ObjectPlacing.LetGo(target.gameObject);
            if (target.TryGetComponent(out VisibilityEffect visibility))
                visibility.Show(visible);
            else
                target.gameObject.SetActive(visible);
        }

        public static void Remove(ExperienceObject target)
        {
            Show(target, false);
            if (target.IsSpawned)
                Object.Destroy(target.gameObject);
        }

        public static void PutBack(ExperienceObject target)
        {
            ObjectPlacing.LetGo(target.gameObject);
            target.transform.SetLocalPositionAndRotation(target.Home.position, target.Home.rotation);
            ObjectPlacing.Stop(target.gameObject);
            if (!target.gameObject.activeSelf)
                Show(target, true);
        }

        public static void Push(ExperienceObject target, PushDirection direction, float speed, Vector3 from)
        {
            var body = target.GetComponentInParent<Rigidbody>();
            if (body == null || body.isKinematic)
                return;
            Vector3 way = body.worldCenterOfMass - from;
            way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.up;
            Vector3 push = direction == PushDirection.Up ? Vector3.up
                : direction == PushDirection.Forward ? target.transform.forward
                : direction == PushDirection.Away ? way : -way;
            body.AddForce(push * speed, ForceMode.VelocityChange);
        }

        public static void Paint(ExperienceObject target, Color color)
        {
            s_Block ??= new MaterialPropertyBlock();
            s_Block.SetColor(s_BaseColorId, color);
            foreach (MeshRenderer renderer in target.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name == ObjectBuilder.ShapeName)
                    renderer.SetPropertyBlock(s_Block);
            }
        }

        // Where someone can stand: on top of something flat, or on the ground below anything else.
        public static Vector3 PlaceToStand(ExperienceObject target)
        {
            const float flat = 0.6f;
            Vector3 place = target.transform.position;
            float top = float.MinValue;
            float bottom = float.MaxValue;
            foreach (Collider part in target.GetComponentsInChildren<Collider>())
            {
                if (part.isTrigger)
                    continue;
                top = Mathf.Max(top, part.bounds.max.y);
                bottom = Mathf.Min(bottom, part.bounds.min.y);
            }
            if (top > bottom && top - bottom < flat)
                return new Vector3(place.x, top, place.z);
            RaycastHit best = default;
            foreach (RaycastHit hit in Physics.RaycastAll(place, Vector3.down, 50f, ~PlayerRig.LayerMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(target.transform) && (best.collider == null || hit.distance < best.distance))
                    best = hit;
            }
            return best.collider != null ? best.point : place;
        }
    }
}
