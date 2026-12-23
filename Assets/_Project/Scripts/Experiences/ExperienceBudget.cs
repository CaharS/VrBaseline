using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Effects;

namespace VrBaseline.Experiences
{
    // Estimates what the open experience costs while it is played. It only warns: how much is too much depends
    // on the headset, and the limits are those of the slowest one.
    public sealed class ExperienceBudget
    {
        public enum Level
        {
            Fine,
            Much,
            TooMuch,
        }

        struct Drawn
        {
            public Vector3 Center;
            public float Radius;
            // From further away it is not drawn.
            public float Farthest;
        }

        const int Directions = 8;
        // Half of what the headset shows from side to side.
        const float HalfView = 50f;

        readonly List<Drawn> _drawn = new List<Drawn>();
        readonly Dictionary<(Material, float, int, int), Bounds> _scenery = new Dictionary<(Material, float, int, int), Bounds>();
        readonly List<Renderer> _renderers = new List<Renderer>();

        // Every part of every object.
        public int Parts { get; private set; }
        // What falls, rolls and gets pushed. Not counting what spawners will add.
        public int Moving { get; private set; }

        public Level PartsLevel => LevelOf(Parts, 1500, 4000);
        public Level MovingLevel => LevelOf(Moving, 40, 100);

        public static Level DrawnLevel(int drawn) => LevelOf(drawn, 100, 200);

        static Level LevelOf(int count, int much, int tooMuch) =>
            count > tooMuch ? Level.TooMuch : count > much ? Level.Much : Level.Fine;

        public void Measure(IReadOnlyDictionary<string, ExperienceObject> objects)
        {
            Parts = 0;
            Moving = 0;
            _drawn.Clear();
            _scenery.Clear();
            foreach (KeyValuePair<string, ExperienceObject> entry in objects)
            {
                ExperienceObject built = entry.Value;
                Parts += built.Data.CountParts();
                if (ObjectBuilder.IsLoose(built.Data))
                    Moving++;
                bool scenery = SceneryMerger.IsScenery(built.Data);
                built.GetComponentsInChildren(_renderers);
                foreach (Renderer renderer in _renderers)
                {
                    if (renderer.name == ObjectBuilder.MarkerName)
                        continue;
                    Bounds bounds = renderer.bounds;
                    // Words are only drawn where they can be read.
                    if (renderer.TryGetComponent(out LODGroup words))
                    {
                        Add(bounds, words.size / (2f * Mathf.Tan(HalfView * Mathf.Deg2Rad) * TextLabel.SmallestReadable));
                        continue;
                    }
                    if (!scenery || !SceneryMerger.TryGroup(renderer, out (Material, float, int, int) group))
                    {
                        Add(bounds);
                        continue;
                    }
                    // Drawn together with the others of its kind.
                    if (_scenery.TryGetValue(group, out Bounds all))
                        bounds.Encapsulate(all);
                    _scenery[group] = bounds;
                }
            }
            foreach (KeyValuePair<(Material, float, int, int), Bounds> group in _scenery)
                Add(group.Value);
        }

        void Add(Bounds bounds, float farthest = float.MaxValue) =>
            _drawn.Add(new Drawn { Center = bounds.center, Radius = bounds.extents.magnitude, Farthest = farthest });

        // The most there is to draw at once from this place, whichever way the player looks.
        public int CountDrawn(Vector3 eye)
        {
            int most = 0;
            for (int d = 0; d < Directions; d++)
            {
                Vector3 look = Quaternion.Euler(0f, d * 360f / Directions, 0f) * Vector3.forward;
                int count = 0;
                for (int i = 0; i < _drawn.Count; i++)
                {
                    Vector3 to = _drawn[i].Center - eye;
                    if (to.sqrMagnitude > _drawn[i].Farthest * _drawn[i].Farthest)
                        continue;
                    to.y = 0f;
                    float distance = to.magnitude;
                    float radius = _drawn[i].Radius;
                    if (distance <= radius || Vector3.Angle(look, to) <= HalfView + Mathf.Asin(radius / distance) * Mathf.Rad2Deg)
                        count++;
                }
                most = Mathf.Max(most, count);
            }
            return most;
        }
    }
}
