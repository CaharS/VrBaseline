using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // One object. Templates, variants and placed objects all use this format; files hold only the
    // differences from the template named in "template". Field names are part of the format.
    public class ObjectData
    {
        public string template = "";
        [Tooltip("What it is called in lists and on the edit bar.")]
        public string name = "";
        // One or two sentences for the museum and the object palette.
        public string description = "";
        // Inherited parts cannot be deleted, only switched off.
        [Tooltip("Off: this part is left out.")]
        public bool enabled = true;

        public ObjectShape shape = ObjectShape.None;
        // Only for the shape of a model. A box as long as there is none.
        [Tooltip("One of the .glb files in your Models folder.")]
        [Word(WordKind.Model)] public string model = "";
        [Tooltip("In metres. Of a part: seen from its object.")]
        [Step(0.05f)] public Vector3 position;
        [Tooltip("In degrees.")]
        [Step(5f)] public Vector3 rotation;
        // Applies to the shape only, children are not scaled.
        [Tooltip("In metres.")]
        [Step(0.05f)] public Vector3 size = Vector3.one;
        public Color color = Color.white;
        // Optional named material from the palette; color is used when empty.
        [Tooltip("None is a plain color.")]
        [Word(WordKind.Material)] public string material = "";
        [Tooltip("Off: everything goes through it.")]
        public bool solid = true;
        public PhysicsData physics = new PhysicsData();
        [Tooltip("Words that sockets, areas and buttons know it by.")]
        public string[] tags = Array.Empty<string>();

        public Dictionary<string, BehaviourData> behaviours = new Dictionary<string, BehaviourData>();
        public Dictionary<string, ObjectData> children = new Dictionary<string, ObjectData>();
        public Dictionary<string, LinkData> links = new Dictionary<string, LinkData>();
        public Dictionary<string, RuleData> rules = new Dictionary<string, RuleData>();

        // Many angles mean the same rotation, so they are only written anew when it is a different one.
        public void Turn(Quaternion to)
        {
            if (Quaternion.Angle(Quaternion.Euler(rotation), to) > 0.02f)
                rotation = to.eulerAngles;
        }

        // "" is the object itself, "arm/handle" a part of a part. Null when there is none.
        public ObjectData FindPart(string path)
        {
            ObjectData current = this;
            if (string.IsNullOrEmpty(path))
                return current;
            foreach (string step in path.Split('/'))
            {
                if (!current.children.TryGetValue(step, out current))
                    return null;
            }
            return current;
        }

        // The object itself and everything under it.
        public int CountParts()
        {
            int count = 1;
            foreach (ObjectData child in children.Values)
                count += child.CountParts();
            return count;
        }

        // How deep parts are inside each other; 0 without any.
        public int CountLevels()
        {
            int deepest = 0;
            foreach (ObjectData child in children.Values)
                deepest = Math.Max(deepest, child.CountLevels() + 1);
            return deepest;
        }
    }
}
