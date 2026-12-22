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
        public IReadOnlyDictionary<string, Component> Behaviours => _behaviours;
        public IReadOnlyDictionary<string, ExperienceObject> Parts => _parts;

        internal void Initialize(string id, ObjectData data)
        {
            Id = id;
            Data = data;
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
