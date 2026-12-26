using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Authoring
{
    // An object or a part by its path, "door" or "door/lock", which stays the same while objects are rebuilt.
    sealed class ObjectMark
    {
        readonly string _part;
        ExperienceObject _owner;
        Transform _target;
        Bounds _bounds;

        public ObjectMark(string path)
        {
            Path = path;
            RuleEdits.SplitPath(path, out string id, out _part);
            Id = id;
        }

        public string Path { get; }
        public string Id { get; }

        // In the world. Only after it was found.
        public Vector3 Center => _target.TransformPoint(_bounds.center);

        public Matrix4x4 ToWorld => _target.localToWorldMatrix;

        // Along its own axes.
        public Bounds Bounds => _bounds;

        // False while it is not there.
        public bool Find(IReadOnlyDictionary<string, ExperienceObject> objects)
        {
            if (!objects.TryGetValue(Id, out ExperienceObject owner) || owner == null)
                return false;
            if (owner != _owner)
            {
                _owner = owner;
                ExperienceObject target = owner.FindPart(_part);
                _target = target != null ? target.transform : null;
                if (_target != null)
                    ObjectBounds.TryMeasure(_target, out _bounds);
            }
            return _target != null;
        }
    }
}
