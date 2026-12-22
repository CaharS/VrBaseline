using UnityEngine;

namespace VrBaseline.Experiences
{
    // The box around everything visible of an object, along the object's own axes.
    public static class ObjectBounds
    {
        public static bool TryMeasure(Transform root, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            Matrix4x4 toRoot = root.worldToLocalMatrix;
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
            {
                Bounds local = renderer.localBounds;
                if (local.size == Vector3.zero)
                    continue;
                Matrix4x4 matrix = toRoot * renderer.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = matrix.MultiplyPoint3x4(Corner(local, i));
                    if (found)
                        bounds.Encapsulate(corner);
                    else
                        bounds = new Bounds(corner, Vector3.zero);
                    found = true;
                }
            }
            return found;
        }

        // Bits 0, 1 and 2 of the index choose the far side in x, y and z.
        public static Vector3 Corner(in Bounds bounds, int index)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            return new Vector3((index & 1) != 0 ? max.x : min.x, (index & 2) != 0 ? max.y : min.y, (index & 4) != 0 ? max.z : min.z);
        }
    }
}
