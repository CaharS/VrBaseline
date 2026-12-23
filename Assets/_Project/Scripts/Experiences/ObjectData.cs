using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Experiences
{
    // One object. Templates, variants and placed objects all use this format; files hold only the
    // differences from the template named in "template". Field names are part of the format.
    public class ObjectData
    {
        public string template = "";
        public string name = "";
        // One or two sentences for the museum and the object palette.
        public string description = "";
        // Inherited parts cannot be deleted, only switched off.
        public bool enabled = true;

        public ObjectShape shape = ObjectShape.None;
        public Vector3 position;
        public Vector3 rotation;
        // Metres. Applies to the shape only, children are not scaled.
        public Vector3 size = Vector3.one;
        public Color color = Color.white;
        // Optional named material from the palette; color is used when empty.
        public string material = "";
        public bool solid = true;
        public PhysicsData physics = new PhysicsData();
        public string[] tags = Array.Empty<string>();

        public Dictionary<string, BehaviourData> behaviours = new Dictionary<string, BehaviourData>();
        public Dictionary<string, ObjectData> children = new Dictionary<string, ObjectData>();
        public Dictionary<string, LinkData> links = new Dictionary<string, LinkData>();

        // Many angles mean the same rotation, so they are only written anew when it is a different one.
        public void Turn(Quaternion to)
        {
            if (Quaternion.Angle(Quaternion.Euler(rotation), to) > 0.02f)
                rotation = to.eulerAngles;
        }

        // The object itself and everything under it.
        public int CountParts()
        {
            int count = 1;
            foreach (ObjectData child in children.Values)
                count += child.CountParts();
            return count;
        }
    }
}
