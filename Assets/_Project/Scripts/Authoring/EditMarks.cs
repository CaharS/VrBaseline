using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // Boxes around the objects and parts that something on a panel is about.
    sealed class EditMarks
    {
        readonly List<ObjectMark> _marks = new List<ObjectMark>();

        // Whatever is not there has no box.
        public void Set(IEnumerable<string> paths)
        {
            _marks.Clear();
            foreach (string path in paths)
                _marks.Add(new ObjectMark(path));
        }

        public void Draw(EditOverlay overlay, IReadOnlyDictionary<string, ExperienceObject> objects, Color32 color)
        {
            for (int i = 0; i < _marks.Count; i++)
            {
                if (_marks[i].Find(objects))
                    overlay.AddBox(_marks[i].ToWorld, _marks[i].Bounds, color);
            }
        }
    }
}
