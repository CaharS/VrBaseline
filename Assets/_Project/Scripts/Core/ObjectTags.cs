using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Core
{
    // Free-form labels such as "ball" or "battery"; filters and sockets match them, case ignored.
    public class ObjectTags : MonoBehaviour
    {
        static readonly List<ObjectTags> s_Active = new List<ObjectTags>();

        [SerializeField] string[] _tags = Array.Empty<string>();

        // Everything with tags that is there right now. For reading only.
        public static IReadOnlyList<ObjectTags> Active => s_Active;

        public string[] Tags => _tags;

        void OnEnable() => s_Active.Add(this);

        void OnDisable() => s_Active.Remove(this);

        public void SetTags(string[] tags) => _tags = tags ?? Array.Empty<string>();

        public bool Has(string tag)
        {
            for (int i = 0; i < _tags.Length; i++)
            {
                if (string.Equals(_tags[i], tag, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
