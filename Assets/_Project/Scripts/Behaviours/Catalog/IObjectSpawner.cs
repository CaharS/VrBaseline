using UnityEngine;

namespace VrBaseline.Behaviours.Catalog
{
    public interface IObjectSpawner
    {
        // Null when the template does not exist.
        GameObject Spawn(string templateId, Vector3 position, Quaternion rotation);
    }
}
