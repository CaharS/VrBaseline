using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace VrBaseline.Experiences.Models
{
    // A model that is ready to be drawn, shared by everything that looks like it.
    public sealed class Model
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        static readonly int CullId = Shader.PropertyToID("_Cull");
        static readonly int CutoffId = Shader.PropertyToID("_Cutoff");
        static readonly int GlowColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int GlowMapId = Shader.PropertyToID("_EmissionMap");

        readonly List<ModelSurface> _surfaces;
        readonly Texture2D[] _pictures;
        readonly Texture2D _palette;
        readonly Dictionary<Color32, Material[]> _materials = new Dictionary<Color32, Material[]>();

        internal Model(string name, ModelContent content, byte[] file)
        {
            File = file;
            Size = content.size;
            Triangles = content.CountTriangles();
            _surfaces = content.surfaces;
            _pictures = new Texture2D[content.pictures.Count];
            Mesh = new Mesh
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                indexFormat = content.vertices.Length > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
                subMeshCount = _surfaces.Count,
            };
            Mesh.SetVertices(content.vertices);
            Mesh.SetNormals(content.normals);
            Mesh.SetUVs(0, content.uvs);
            for (int i = 0; i < _surfaces.Count; i++)
                Mesh.SetTriangles(content.triangles[i], i, false);
            Mesh.bounds = new Bounds(Vector3.zero, content.size);
            if (content.hull != null)
                Hull = CreateHull(name, content.hull);
            if (content.palette.Length == 0)
                return;
            _palette = new Texture2D(GlbFile.PaletteWidth, content.palette.Length / GlbFile.PaletteWidth, TextureFormat.RGBA32, false)
            {
                name = name + " Colors",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            _palette.SetPixels32(content.palette);
            _palette.Apply(false, true);
        }

        public Mesh Mesh { get; }
        public Vector3 Size { get; }
        public int Triangles { get; }
        // As it came, to be sent along.
        public byte[] File { get; }
        // Only to collide with. Null when it is flat.
        internal Mesh Hull { get; }

        // Only the points count, but a mesh without triangles is none.
        static Mesh CreateHull(string name, Vector3[] points)
        {
            var triangles = new int[points.Length * 3];
            for (int i = 0; i < triangles.Length; i++)
                triangles[i] = (i / 3 + i % 3) % points.Length;
            return new Mesh { name = name + " Hull", hideFlags = HideFlags.DontSave, vertices = points, triangles = triangles };
        }

        // The pictures that anything of it uses.
        internal List<int> PicturesToLoad()
        {
            var used = new List<int>();
            foreach (ModelSurface surface in _surfaces)
            {
                if (surface.picture >= 0 && !used.Contains(surface.picture))
                    used.Add(surface.picture);
                if (surface.glowPicture >= 0 && !used.Contains(surface.glowPicture))
                    used.Add(surface.glowPicture);
            }
            return used;
        }

        // Takes long enough to do only one in a frame.
        internal void LoadPicture(int index, ArraySegment<byte> picture)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = Mesh.name + " " + index, hideFlags = HideFlags.DontSave };
            if (!texture.LoadImage(picture.AsSpan().ToArray()))
            {
                Object.DestroyImmediate(texture);
                return;
            }
            if (texture.width % 4 == 0 && texture.height % 4 == 0)
                texture.Compress(false);
            texture.anisoLevel = 4;
            foreach (ModelSurface surface in _surfaces)
            {
                if (surface.picture != index)
                    continue;
                texture.wrapMode = surface.clamps ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                texture.filterMode = surface.isPixelated ? FilterMode.Point : FilterMode.Bilinear;
                break;
            }
            texture.Apply(false, true);
            _pictures[index] = texture;
        }

        // One for each part of the mesh. White leaves it as it is.
        internal Material[] MaterialsFor(Color tint, ObjectPalette palette)
        {
            if (_materials.TryGetValue(tint, out Material[] materials) && materials[0] != null)
                return materials;
            materials = new Material[_surfaces.Count];
            for (int i = 0; i < materials.Length; i++)
                materials[i] = CreateMaterial(_surfaces[i], tint, palette);
            _materials[tint] = materials;
            return materials;
        }

        Material CreateMaterial(ModelSurface surface, Color tint, ObjectPalette palette)
        {
            bool unlit = surface.kind == ModelSurface.Kind.Unlit;
            bool glows = unlit || surface.glow.maxColorComponent > 0f;
            Material source = surface.kind == ModelSurface.Kind.SeeThrough || tint.a < 1f ? palette.SeeThrough
                : surface.kind == ModelSurface.Kind.Cutout ? palette.Cutout : glows ? palette.Glowing : palette.Colored;
            var material = new Material(source) { name = Mesh.name, hideFlags = HideFlags.DontSave };
            Texture2D picture = surface.picture >= 0 ? _pictures[surface.picture] : _palette;
            Color color = surface.color * tint;
            material.SetTexture(BaseMapId, picture);
            material.SetColor(BaseColorId, color);
            material.SetFloat(CullId, surface.twoSided ? (float)CullMode.Off : (float)CullMode.Back);
            if (surface.kind == ModelSurface.Kind.Cutout)
                material.SetFloat(CutoffId, surface.cutoff);
            if (source != palette.Glowing)
                return material;
            if (unlit)
            {
                material.SetColor(BaseColorId, Color.black);
                material.SetColor(GlowColorId, color.linear);
                material.SetTexture(GlowMapId, picture);
            }
            else
            {
                material.SetColor(GlowColorId, surface.glow);
                material.SetTexture(GlowMapId, surface.glowPicture >= 0 ? _pictures[surface.glowPicture] : null);
            }
            return material;
        }

        internal void Release()
        {
            Destroy(Mesh);
            Destroy(Hull);
            Destroy(_palette);
            foreach (Texture2D picture in _pictures)
                Destroy(picture);
            foreach (Material[] materials in _materials.Values)
            {
                foreach (Material material in materials)
                    Destroy(material);
            }
            _materials.Clear();
        }

        static void Destroy(Object asset)
        {
            if (Application.isPlaying)
                Object.Destroy(asset);
            else
                Object.DestroyImmediate(asset);
        }
    }
}
