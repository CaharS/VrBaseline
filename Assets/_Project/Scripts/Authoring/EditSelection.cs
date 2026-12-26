using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Authoring
{
    // The objects, or the parts of one object, that the tools work on, by their paths. One is measured along its own axes; several get one box around them all
    // and are moved, turned and resized as if they were a single thing.
    public sealed class EditSelection
    {
        struct Item
        {
            public string Id;
            public ExperienceObject Object;
            // In the object's own axes.
            public Bounds Bounds;
            // In the axes of the selection, from when it was last measured.
            public Pose Place;
        }

        readonly List<Item> _items = new List<Item>();
        readonly List<string> _ids = new List<string>();
        // A group that was turned keeps its box turned.
        Quaternion _turn = Quaternion.identity;

        public int Count => _items.Count;
        public IReadOnlyList<string> Ids => _ids;
        // Null when it is not exactly one.
        public ExperienceObject Single => _items.Count == 1 ? _items[0].Object : null;

        // Where the selection is, and its box in those axes before it is resized.
        public Pose Pose { get; private set; }
        public Bounds Bounds { get; private set; }
        public float Factor { get; private set; } = 1f;
        public Matrix4x4 ToWorld => Matrix4x4.TRS(Pose.position, Pose.rotation, Vector3.one * Factor);

        public bool Contains(ExperienceObject target)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Object == target)
                    return true;
            }
            return false;
        }

        public ExperienceObject ObjectAt(int index) => _items[index].Object;

        public Bounds BoundsAt(int index) => _items[index].Bounds;

        public void Clear()
        {
            _items.Clear();
            _ids.Clear();
            Straighten();
        }

        // Null for nothing.
        public void Set(ExperienceObject target)
        {
            Clear();
            if (target != null)
                Add(target);
        }

        public void Add(ExperienceObject target)
        {
            ObjectBounds.TryMeasure(target.transform, out Bounds bounds);
            string path = target.Path;
            _items.Add(new Item { Id = path, Object = target, Bounds = bounds });
            _ids.Add(path);
            Straighten();
        }

        // Others in the same arrangement, like the copies of what is selected.
        public void Swap(IReadOnlyList<string> ids, Func<string, ExperienceObject> find)
        {
            _items.Clear();
            _ids.Clear();
            foreach (string id in ids)
            {
                ExperienceObject target = find(id);
                if (target == null)
                    continue;
                ObjectBounds.TryMeasure(target.transform, out Bounds bounds);
                _items.Add(new Item { Id = id, Object = target, Bounds = bounds });
                _ids.Add(id);
            }
            Measure();
        }

        public void Remove(ExperienceObject target)
        {
            int index = _ids.IndexOf(target.Path);
            if (index < 0)
                return;
            _items.RemoveAt(index);
            _ids.RemoveAt(index);
            Straighten();
        }

        // Rebuilt objects are new ones with the same id, and some may be gone. True when anything is different.
        public bool Refresh(Func<string, ExperienceObject> find)
        {
            bool changed = false;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Item item = _items[i];
                ExperienceObject current = find(item.Id);
                // Asked first: an object that is already destroyed equals one that is not there.
                if (current == null)
                {
                    _items.RemoveAt(i);
                    _ids.RemoveAt(i);
                    changed = true;
                    continue;
                }
                if (current == item.Object)
                    continue;
                changed = true;
                item.Object = current;
                ObjectBounds.TryMeasure(current.transform, out item.Bounds);
                _items[i] = item;
            }
            if (changed)
                Measure();
            return changed;
        }

        // The box of a group stands upright again.
        public void Straighten()
        {
            _turn = Quaternion.identity;
            Measure();
        }

        // From where the objects are right now, which also changes while they fall. Not while Show moves them.
        public void Measure()
        {
            Factor = 1f;
            if (_items.Count == 0)
            {
                Pose = Pose.identity;
                Bounds = default;
                return;
            }
            Transform first = _items[0].Object.transform;
            bool group = _items.Count > 1;
            // At the first object, so that on the grid this one is where it would be alone.
            Pose = new Pose(first.position, group ? _turn : first.rotation);
            Quaternion back = Quaternion.Inverse(Pose.rotation);
            Bounds all = _items[0].Bounds;
            for (int i = 0; i < _items.Count; i++)
            {
                Item item = _items[i];
                Transform target = item.Object.transform;
                item.Place = new Pose(back * (target.position - Pose.position), back * target.rotation);
                _items[i] = item;
                if (!group)
                    continue;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 corner = item.Place.position + item.Place.rotation * ObjectBounds.Corner(item.Bounds, c);
                    if (i == 0 && c == 0)
                        all = new Bounds(corner, Vector3.zero);
                    else
                        all.Encapsulate(corner);
                }
            }
            Bounds = all;
        }

        // Moves, turns and resizes everything together. Only what is seen, until it is written to the document.
        public void Show(Pose pose, float factor)
        {
            Pose = pose;
            Factor = factor;
            if (_items.Count > 1)
                _turn = pose.rotation;
            for (int i = 0; i < _items.Count; i++)
            {
                Item item = _items[i];
                Transform target = item.Object.transform;
                target.SetPositionAndRotation(pose.position + pose.rotation * (item.Place.position * factor), pose.rotation * item.Place.rotation);
                target.localScale = Vector3.one * factor;
            }
        }
    }
}
