using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Experiences
{
    // Ties a built object to its data. Every part of an object has one.
    public class ExperienceObject : MonoBehaviour
    {
        readonly Dictionary<string, Component> _behaviours = new Dictionary<string, Component>();
        readonly Dictionary<string, ExperienceObject> _parts = new Dictionary<string, ExperienceObject>();

        public string Id { get; private set; }
        public ObjectData Data { get; private set; }

        // Of a part, with the object it belongs to: "car/wheel".
        public string Path
        {
            get
            {
                string path = Id;
                for (Transform parent = transform.parent; parent != null && parent.TryGetComponent(out ExperienceObject above); parent = parent.parent)
                    path = above.Id + "/" + path;
                return path;
            }
        }

        // Where it was put when it was built, seen from what it belongs to.
        internal Pose Home { get; set; }
        // Made while playing. The others are placed in the experience.
        internal bool IsSpawned { get; set; }
        public IReadOnlyDictionary<string, Component> Behaviours => _behaviours;
        public IReadOnlyDictionary<string, ExperienceObject> Parts => _parts;

        internal void Initialize(string id, ObjectData data)
        {
            Id = id;
            Data = data;
            Home = new Pose(transform.localPosition, transform.localRotation);
        }

        internal void AddBehaviour(string key, Component behaviour) => _behaviours.Add(key, behaviour);

        internal void AddPart(string key, ExperienceObject part) => _parts.Add(key, part);

        // "" is the object itself, "arm/handle" a part of a part. Null when there is none.
        public ExperienceObject FindPart(string path)
        {
            ExperienceObject current = this;
            if (string.IsNullOrEmpty(path))
                return current;
            foreach (string step in path.Split('/'))
            {
                if (!current._parts.TryGetValue(step, out current))
                    return null;
            }
            return current;
        }
    }
}
