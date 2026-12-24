using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    // One box around every solid collider of a body, in the body's own space. Parts that move on their own count
    // where they are now.
    static class BodyBox
    {
        static readonly List<Collider> s_Parts = new List<Collider>();

        public static bool TryMeasure(Rigidbody body, out Bounds box)
        {
            box = default;
            bool any = false;
            Matrix4x4 toLocal = body.transform.worldToLocalMatrix;
            body.GetComponentsInChildren(s_Parts);
            for (int i = 0; i < s_Parts.Count; i++)
            {
                Collider part = s_Parts[i];
                if (part.isTrigger || part.attachedRigidbody != body)
                    continue;
                Bounds own = LocalBounds(part);
                Matrix4x4 matrix = toLocal * part.transform.localToWorldMatrix;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner >> 1 & 2) - 1);
                    Vector3 point = matrix.MultiplyPoint3x4(own.center + Vector3.Scale(own.extents, sign));
                    if (any)
                        box.Encapsulate(point);
                    else
                        box = new Bounds(point, Vector3.zero);
                    any = true;
                }
            }
            s_Parts.Clear();
            return any;
        }

        static Bounds LocalBounds(Collider part)
        {
            switch (part)
            {
                case BoxCollider box:
                    return new Bounds(box.center, box.size);
                case SphereCollider sphere:
                    return new Bounds(sphere.center, Vector3.one * (sphere.radius * 2f));
                case CapsuleCollider capsule:
                    Vector3 size = Vector3.one * (capsule.radius * 2f);
                    size[capsule.direction] = Mathf.Max(capsule.height, capsule.radius * 2f);
                    return new Bounds(capsule.center, size);
                case MeshCollider mesh when mesh.sharedMesh != null:
                    return mesh.sharedMesh.bounds;
                default:
                    return new Bounds(Vector3.zero, Vector3.zero);
            }
        }
    }
}
