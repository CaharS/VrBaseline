using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Authoring
{
    // Boxes around the objects and parts that something on a panel is about. Their paths stay the same while the
    // objects are rebuilt.
    sealed class EditMarks
    {
        sealed class Mark
        {
            public string Id;
            public string Part;
            public ExperienceObject Owner;
            public ExperienceObject Target;
            public Bounds Bounds;
        }

        readonly List<Mark> _marks = new List<Mark>();

        // "door" or "door/lock"; whatever is not there has no box.
        public void Set(IEnumerable<string> paths)
        {
            _marks.Clear();
            foreach (string path in paths)
            {
                RuleEdits.SplitPath(path, out string id, out string part);
                _marks.Add(new Mark { Id = id, Part = part });
            }
        }

        public void Clear() => _marks.Clear();

        public void Draw(EditOverlay overlay, IReadOnlyDictionary<string, ExperienceObject> objects, Color32 color)
        {
            for (int i = 0; i < _marks.Count; i++)
            {
                Mark mark = _marks[i];
                if (!objects.TryGetValue(mark.Id, out ExperienceObject owner) || owner == null)
                    continue;
                if (owner != mark.Owner)
                {
                    mark.Owner = owner;
                    mark.Target = owner.FindPart(mark.Part);
                    if (mark.Target != null)
                        ObjectBounds.TryMeasure(mark.Target.transform, out mark.Bounds);
                }
                if (mark.Target != null)
                    overlay.AddBox(mark.Target.transform.localToWorldMatrix, mark.Bounds, color);
            }
        }
    }
}
