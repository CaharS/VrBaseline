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
            [Tooltip("Copied once per colour, like the unnamed material. Otherwise the object's colour is ignored.")]
            public bool tinted;
        }

        [Tooltip("Copied once per colour for objects without a named material.")]
        [SerializeField] Material _colored;
        [Tooltip("Copied instead when the colour is partly see-through.")]
        [SerializeField] Material _seeThrough;
        [Tooltip("Unlit material using vertex colours, for confetti and trajectory lines.")]
        [SerializeField] Material _effect;
        [Tooltip("For models with holes in their picture. An asset of its own, so that builds have what it takes.")]
        [SerializeField] Material _cutout;
        [Tooltip("For models that bring their own light.")]
        [SerializeField] Material _glowing;
        [SerializeField] Entry[] _named = Array.Empty<Entry>();

        // Runtime copies, shared by every object of the same colour so they still batch.
        [NonSerialized] readonly Dictionary<(Material, Color32), Material> _byColor = new Dictionary<(Material, Color32), Material>();

        public Material Effect => _effect;
        internal Material Colored => _colored;
        internal Material SeeThrough => _seeThrough;
        internal Material Cutout => _cutout;
        internal Material Glowing => _glowing;

        public List<string> Names
        {
            get
            {
                var names = new List<string>();
                foreach (Entry entry in _named)
                    names.Add(entry.name);
                return names;
            }
        }

        public Material Get(string materialName, Color color)
        {
            if (!string.IsNullOrEmpty(materialName))
            {
                for (int i = 0; i < _named.Length; i++)
                {
                    if (string.Equals(_named[i].name, materialName, StringComparison.OrdinalIgnoreCase))
                        return _named[i].tinted ? Tinted(_named[i].material, color) : _named[i].material;
                }
                Debug.LogWarning($"The palette has no material named '{materialName}'.", this);
            }

            return Tinted(color.a < 1f ? _seeThrough : _colored, color);
        }

        Material Tinted(Material source, Color color)
        {
            (Material, Color32) key = (source, color);
            if (!_byColor.TryGetValue(key, out Material material) || material == null)
            {
                material = new Material(source) { name = source.name + " " + ColorUtility.ToHtmlStringRGBA(color), hideFlags = HideFlags.DontSave };
                material.SetColor(BaseColorId, color);
                _byColor[key] = material;
            }
            return material;
        }
    }
}
