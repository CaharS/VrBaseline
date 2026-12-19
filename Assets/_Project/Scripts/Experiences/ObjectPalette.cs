using System;
using System.Collections.Generic;
using UnityEngine;

namespace VrBaseline.Experiences
{
    // Materials available to objects built from data.
    [CreateAssetMenu(menuName = "VrBaseline/Object Palette")]
    public class ObjectPalette : ScriptableObject
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Serializable]
        struct Entry
        {
            public string name;
            public Material material;
        }

        [Tooltip("Copied once per colour for objects without a named material.")]
        [SerializeField] Material _colored;
        [Tooltip("Unlit material using vertex colours, for confetti and trajectory lines.")]
        [SerializeField] Material _effect;
        [SerializeField] Entry[] _named = Array.Empty<Entry>();

        // Runtime copies, shared by every object of the same colour so they still batch.
        [NonSerialized] readonly Dictionary<Color32, Material> _byColor = new Dictionary<Color32, Material>();

        public Material Effect => _effect;

        public Material Get(string materialName, Color color)
        {
            if (!string.IsNullOrEmpty(materialName))
            {
                for (int i = 0; i < _named.Length; i++)
                {
                    if (string.Equals(_named[i].name, materialName, StringComparison.OrdinalIgnoreCase))
                        return _named[i].material;
                }
                Debug.LogWarning($"The palette has no material named '{materialName}'.", this);
            }

            Color32 key = color;
            if (!_byColor.TryGetValue(key, out Material material) || material == null)
            {
                material = new Material(_colored) { name = "Color " + ColorUtility.ToHtmlStringRGB(color), hideFlags = HideFlags.DontSave };
                material.SetColor(BaseColorId, color);
                _byColor[key] = material;
            }
            return material;
        }
    }
}
