using UnityEngine;

namespace VrBaseline.Behaviours.Objects
{
    // The resources of one kind a device can reach: built into it or seated in its sockets.
    public sealed class ResourceSupply
    {
        readonly Resource[] _builtIn;
        readonly Socket[] _sockets;
        readonly string _kind;

        // part: optional name of the child part to look in; empty looks in the whole device.
        public ResourceSupply(Transform device, string part, string kind)
        {
            _kind = kind;
            Transform root = string.IsNullOrEmpty(part) ? device : device.Find(part);
            if (root == null)
            {
                Debug.LogWarning($"{device.name} has no part named '{part}'", device);
                root = device;
            }
            _builtIn = root.GetComponentsInChildren<Resource>(true);
            _sockets = root.GetComponentsInChildren<Socket>(true);
        }

        public Resource FindAvailable(float amount)
        {
            for (int i = 0; i < _builtIn.Length; i++)
            {
                if (HasAvailable(_builtIn[i], amount))
                    return _builtIn[i];
            }
            for (int i = 0; i < _sockets.Length; i++)
            {
                Resource seated = _sockets[i].SeatedResource;
                if (HasAvailable(seated, amount))
                    return seated;
            }
            return null;
        }

        public Resource FindRoom()
        {
            for (int i = 0; i < _builtIn.Length; i++)
            {
                if (HasRoom(_builtIn[i]))
                    return _builtIn[i];
            }
            for (int i = 0; i < _sockets.Length; i++)
            {
                Resource seated = _sockets[i].SeatedResource;
                if (HasRoom(seated))
                    return seated;
            }
            return null;
        }

        bool HasAvailable(Resource resource, float amount) =>
            resource != null && resource.IsKind(_kind) && resource.Available > 0f && resource.Available + 1e-4f >= amount;

        bool HasRoom(Resource resource) => resource != null && resource.IsKind(_kind) && resource.Room > 0f;
    }
}
