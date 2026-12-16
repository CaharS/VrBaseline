using System;
using UnityEngine;

namespace VrBaseline.Core
{
    // Free-form labels such as "ball" or "battery"; filters and sockets match them, case ignored.
    public class ObjectTags : MonoBehaviour
    {
        [SerializeField] string[] _tags = Array.Empty<string>();

        public string[] Tags => _tags;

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
