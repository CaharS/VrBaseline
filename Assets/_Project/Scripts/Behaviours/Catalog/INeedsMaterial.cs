using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    // Behaviours that draw something themselves; the loader hands them a vertex-coloured unlit material before Awake.
    public interface INeedsMaterial
    {
        void SetMaterial(Material material);
    }
}
