using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace VrBaseline.Experiences.Models
{
    // Reads a .glb file into one shape. Models come from strangers inside their experiences: nothing is read outside
    // of the file, and nothing is made that is larger than the limits. Safe on any thread.
    public sealed class GlbFile
    {
        public const string Extension = ".glb";
        public const int MaxBytes = 512 * 1024 * 1024;
        internal const int MaxTriangles = 10_000_000;
        internal const int MaxVertices = 20_000_000;
        internal const int MaxPictureSide = 8192;
        const int MaxJsonBytes = 64 * 1024 * 1024;
        const int MaxNodes = 200_000;
        const int HeaderBytes = 12;
        const uint Magic = 0x46546C67;
        const uint JsonChunk = 0x4E4F534A;
        const uint BinaryChunk = 0x004E4942;
        internal const int PaletteWidth = 256;
        // Beyond these a model was made in other units, and is brought to 1 metre.
        const float Longest = ObjectSizing.Longest;
        const float Shortest = ObjectSizing.Shortest;

        static readonly string[] s_Unreadable = { "KHR_draco_mesh_compression", "EXT_meshopt_compression", "KHR_meshopt_compression" };

        readonly byte[] _file;
        readonly JObject _json;
        readonly ArraySegment<byte> _binary;
        readonly List<ArraySegment<byte>> _buffers = new List<ArraySegment<byte>>();
        readonly JArray _nodes;
        readonly Matrix4x4[] _places;
        readonly ModelContent _content = new ModelContent();
        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Vector2> _uvs = new List<Vector2>();
        readonly Dictionary<ModelSurface, List<int>> _triangles = new Dictionary<ModelSurface, List<int>>();
        // Colours without a picture, and the vertices that still say which one they have instead of where it is.
        readonly Dictionary<int, int> _colors = new Dictionary<int, int>();
        readonly List<Color32> _palette = new List<Color32>();
        readonly List<(int Start, int End)> _painted = new List<(int, int)>();
        long _indexCount;

        // Throws InvalidDataException with a reason a player can understand.
        public static ModelContent Read(byte[] file)
        {
            try
            {
                return new GlbFile(file).Build();
            }
            catch (Exception exception) when (!(exception is InvalidDataException) && !(exception is OutOfMemoryException))
            {
                throw new InvalidDataException("This file is damaged or is not a model.", exception);
            }
        }

        GlbFile(byte[] file)
        {
            _file = file;
            if (file.Length < HeaderBytes || BitConverter.ToUInt32(file, 0) != Magic)
                throw new InvalidDataException("This is not a .glb file.");
            if (BitConverter.ToUInt32(file, 4) != 2)
                throw new InvalidDataException("This .glb file is of a version that cannot be read.");
            long at = HeaderBytes;
            while (at + 8 <= file.Length)
            {
                uint length = BitConverter.ToUInt32(file, (int)at);
                uint kind = BitConverter.ToUInt32(file, (int)at + 4);
                at += 8;
                if (at + length > file.Length)
                    throw new InvalidDataException("This file is not complete.");
                if (kind == JsonChunk && _json == null)
                {
                    if (length > MaxJsonBytes)
                        throw new InvalidDataException("This model has too many parts.");
                    _json = JObject.Parse(Encoding.UTF8.GetString(file, (int)at, (int)length));
                }
                else if (kind == BinaryChunk && _binary.Array == null)
                {
                    _binary = new ArraySegment<byte>(file, (int)at, (int)length);
                }
                at += length;
            }
            if (_json == null)
                throw new InvalidDataException("There is nothing in this file.");
            foreach (JToken extension in _json["extensionsRequired"] as JArray ?? new JArray())
            {
                if (Array.IndexOf(s_Unreadable, (string)extension) >= 0)
                    throw new InvalidDataException("This model is compressed. Export it again without compression.");
            }
            foreach (JToken buffer in List("buffers"))
                _buffers.Add(OpenBuffer((JObject)buffer));
            _nodes = List("nodes");
            if (_nodes.Count > MaxNodes)
                throw new InvalidDataException("This model has too many parts.");
            _places = new Matrix4x4[_nodes.Count];
        }

        JArray List(string name) => _json[name] as JArray ?? new JArray();

        ArraySegment<byte> OpenBuffer(JObject buffer)
        {
            string uri = buffer.Value<string>("uri");
            return uri == null ? _binary : TryReadInline(uri, out ArraySegment<byte> data) ? data
                : throw new InvalidDataException("Part of this model is in another file. Export it as one .glb.");
        }

        static bool TryReadInline(string uri, out ArraySegment<byte> data)
        {
            data = default;
            int comma = uri.IndexOf(";base64,", StringComparison.Ordinal);
            if (!uri.StartsWith("data:", StringComparison.Ordinal) || comma < 0)
                return false;
            data = new ArraySegment<byte>(Convert.FromBase64String(uri.Substring(comma + 8)));
            return true;
        }

        ModelContent Build()
        {
            foreach (JToken image in List("images"))
                _content.pictures.Add(OpenPicture((JObject)image));

            // Places first: a skin can hang on nodes that come later.
            List<int> shown = PlaceNodes();
            foreach (int node in shown)
            {
                if (_nodes[node].Value<int?>("mesh") is int mesh)
                    AddMesh((JObject)List("meshes")[mesh], _places[node], _nodes[node].Value<int?>("skin"));
            }
            if (_indexCount == 0)
                throw new InvalidDataException("There is no surface in this model.");
            FinishPalette();
            Center();
            foreach (KeyValuePair<ModelSurface, List<int>> surface in _triangles)
            {
                _content.surfaces.Add(surface.Key);
                _content.triangles.Add(surface.Value.ToArray());
            }
            _content.vertices = _vertices.ToArray();
            _content.hull = ModelHull.Find(_content.vertices, _content.size);
            _content.normals = _normals.ToArray();
            _content.uvs = _uvs.ToArray();
            return _content;
        }

        // ---- Nodes

        // Returns the ones of the scene that is shown.
        List<int> PlaceNodes()
        {
            var roots = new List<int>();
            if (List("scenes") is JArray scenes && scenes.Count > 0)
            {
                foreach (JToken root in scenes[_json.Value<int?>("scene") ?? 0]["nodes"] as JArray ?? new JArray())
                    roots.Add((int)root);
            }
            else
            {
                var children = new HashSet<int>();
                foreach (JToken node in _nodes)
                {
                    foreach (JToken child in node["children"] as JArray ?? new JArray())
                        children.Add((int)child);
                }
                for (int i = 0; i < _nodes.Count; i++)
                {
                    if (!children.Contains(i))
                        roots.Add(i);
                }
            }

            var shown = new List<int>();
            var seen = new HashSet<int>();
            var open = new Stack<(int Node, Matrix4x4 Above)>();
            for (int i = roots.Count - 1; i >= 0; i--)
                open.Push((roots[i], Matrix4x4.identity));
            while (open.Count > 0)
            {
                (int index, Matrix4x4 above) = open.Pop();
                // A node has one place. In a damaged file it could be inside of itself.
                if (!seen.Add(index))
                    continue;
                var node = (JObject)_nodes[index];
                _places[index] = above * PlaceOf(node);
                shown.Add(index);
                foreach (JToken child in node["children"] as JArray ?? new JArray())
                    open.Push(((int)child, _places[index]));
            }
            return shown;
        }

        static Matrix4x4 PlaceOf(JObject node)
        {
            if (node["matrix"] is JArray matrix)
            {
                var place = new Matrix4x4();
                for (int i = 0; i < 16; i++)
                    place[i] = (float)matrix[i];
                return place;
            }
            var turn = node["rotation"] as JArray;
            Quaternion rotation = turn != null ? new Quaternion((float)turn[0], (float)turn[1], (float)turn[2], (float)turn[3]) : Quaternion.identity;
            return Matrix4x4.TRS(ReadVector(node["translation"], Vector3.zero), rotation.normalized, ReadVector(node["scale"], Vector3.one));
        }

        static Vector3 ReadVector(JToken token, Vector3 usual) =>
            token is JArray list ? new Vector3((float)list[0], (float)list[1], (float)list[2]) : usual;

        // ---- Shapes

        void AddMesh(JObject mesh, Matrix4x4 place, int? skin)
        {
            foreach (JToken primitive in (JArray)mesh["primitives"])
                AddPrimitive((JObject)primitive, place, skin);
        }

        void AddPrimitive(JObject primitive, Matrix4x4 place, int? skin)
        {
            int mode = primitive.Value<int?>("mode") ?? 4;
            // Points and lines have no surface.
            if (mode < 4 || !(primitive["attributes"] is JObject attributes) || !(attributes.Value<int?>("POSITION") is int positionIndex))
                return;
            float[] positions = ReadFloats(positionIndex, 3);
            int count = positions.Length / 3;
            int[] order = ReadOrder(primitive.Value<int?>("indices"), count, mode);
            if (order.Length == 0)
                return;
            _indexCount += order.Length;
            if (_indexCount / 3 > MaxTriangles)
                throw new InvalidDataException($"This model has more than {MaxTriangles / 1_000_000} million triangles.");

            ModelSurface surface = ReadSurface(primitive.Value<int?>("material"), out Color color, out int uvSet, out Matrix4x4 uvPlace);
            bool painted = surface.picture == ModelSurface.Palette;
            float[] normals = ReadOptional(attributes, "NORMAL", 3, count);
            float[] uvs = painted && surface.glowPicture < 0 ? null : ReadOptional(attributes, "TEXCOORD_" + uvSet, 2, count);
            float[] colors = painted ? ReadColors(attributes, count, out _) : null;
            Matrix4x4[] skinned = skin.HasValue ? ReadSkin((JObject)List("skins")[skin.Value], attributes, count) : null;

            // Corners get vertices of their own where neighbours differ in more than their place.
            bool apart = normals == null || colors != null;
            if (!_triangles.TryGetValue(surface, out List<int> triangles))
                _triangles.Add(surface, triangles = new List<int>());
            int start = _vertices.Count;
            long added = apart ? order.Length : count;
            if (start + added > MaxVertices)
                throw new InvalidDataException($"This model has more than {MaxVertices / 1_000_000} million points.");

            int single = painted && colors == null ? PaletteIndex(color) : 0;
            // Unity looks the other way along x, which turns every triangle around. So does a mirrored place.
            bool turned = place.determinant >= 0f;
            Matrix4x4 slopes = skinned == null ? place.inverse.transpose : default;

            void AddVertex(int i, int paint, Vector3? slope)
            {
                Matrix4x4 at = skinned != null ? skinned[i] : place;
                Vector3 position = at.MultiplyPoint3x4(new Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]));
                _vertices.Add(new Vector3(-Finite(position.x), Finite(position.y), Finite(position.z)));
                if (slope == null)
                {
                    var normal = new Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
                    normal = (skinned != null ? at.inverse.transpose : slopes).MultiplyVector(normal).normalized;
                    slope = new Vector3(-Finite(normal.x), Finite(normal.y), Finite(normal.z));
                }
                _normals.Add(slope.Value);
                if (painted)
                {
                    _uvs.Add(new Vector2(paint, 0f));
                    return;
                }
                Vector2 uv = uvs != null ? uvPlace.MultiplyPoint3x4(new Vector2(uvs[i * 2], uvs[i * 2 + 1])) : Vector2.zero;
                _uvs.Add(new Vector2(Finite(uv.x), 1f - Finite(uv.y)));
            }

            if (!apart)
            {
                for (int i = 0; i < count; i++)
                    AddVertex(i, single, null);
                for (int i = 0; i < order.Length; i += 3)
                    AddTriangle(triangles, start + order[i], start + order[i + 1], start + order[i + 2], turned);
            }
            else
            {
                for (int i = 0; i < order.Length; i += 3)
                {
                    int paint = colors != null ? PaletteIndex(color * MeanColor(colors, order[i], order[i + 1], order[i + 2]), true) : single;
                    int first = _vertices.Count;
                    for (int corner = 0; corner < 3; corner++)
                        AddVertex(order[i + corner], paint, normals == null ? Vector3.up : (Vector3?)null);
                    AddTriangle(triangles, first, first + 1, first + 2, turned);
                    if (normals != null)
                        continue;
                    int last = triangles.Count;
                    Vector3 a = _vertices[triangles[last - 3]];
                    Vector3 flat = Vector3.Cross(_vertices[triangles[last - 2]] - a, _vertices[triangles[last - 1]] - a).normalized;
                    for (int corner = 0; corner < 3; corner++)
                        _normals[first + corner] = flat;
                }
            }
            if (painted)
                _painted.Add((start, _vertices.Count));
        }

        static void AddTriangle(List<int> triangles, int a, int b, int c, bool turned)
        {
            triangles.Add(a);
            triangles.Add(turned ? c : b);
            triangles.Add(turned ? b : c);
        }

        static float Finite(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0f : value;

        // Three for every triangle, also from strips and fans.
        int[] ReadOrder(int? accessor, int vertices, int mode)
        {
            int[] order;
            if (accessor.HasValue)
            {
                order = ReadWhole(accessor.Value, 1);
                foreach (int index in order)
                {
                    if (index < 0 || index >= vertices)
                        throw new InvalidDataException("This model is damaged.");
                }
            }
            else
            {
                order = new int[vertices];
                for (int i = 0; i < vertices; i++)
                    order[i] = i;
            }
            if (mode == 4)
            {
                Array.Resize(ref order, order.Length / 3 * 3);
                return order;
            }
            var triangles = new int[Math.Max(0, order.Length - 2) * 3];
            for (int i = 0; i < triangles.Length / 3; i++)
            {
                bool odd = mode == 5 && i % 2 == 1;
                triangles[i * 3] = mode == 5 ? order[i] : order[0];
                triangles[i * 3 + 1] = order[i + (odd ? 2 : 1)];
                triangles[i * 3 + 2] = order[i + (odd ? 1 : 2)];
            }
            return triangles;
        }

        // Where each vertex of a character is while it stands as it was exported.
        Matrix4x4[] ReadSkin(JObject skin, JObject attributes, int count)
        {
            if (!(attributes.Value<int?>("JOINTS_0") is int jointIndex) || !(attributes.Value<int?>("WEIGHTS_0") is int weightIndex))
                return null;
            int[] joints = ReadWhole(jointIndex, 4);
            float[] weights = ReadFloats(weightIndex, 4);
            if (joints.Length != count * 4 || weights.Length != count * 4)
                throw new InvalidDataException("This model is damaged.");
            var bones = (JArray)skin["joints"];
            float[] unbind = skin.Value<int?>("inverseBindMatrices") is int matrices ? ReadFloats(matrices, 16) : null;
            var places = new Matrix4x4[bones.Count];
            for (int i = 0; i < places.Length; i++)
            {
                places[i] = _places[(int)bones[i]];
                if (unbind == null)
                    continue;
                var back = new Matrix4x4();
                for (int k = 0; k < 16; k++)
                    back[k] = unbind[i * 16 + k];
                places[i] *= back;
            }
            var result = new Matrix4x4[count];
            for (int i = 0; i < count; i++)
            {
                var sum = new Matrix4x4();
                float total = 0f;
                for (int j = 0; j < 4; j++)
                {
                    float weight = weights[i * 4 + j];
                    if (weight <= 0f)
                        continue;
                    total += weight;
                    Matrix4x4 bone = places[joints[i * 4 + j]];
                    for (int k = 0; k < 16; k++)
                        sum[k] += bone[k] * weight;
                }
                for (int k = 0; k < 16 && total > 0f; k++)
                    sum[k] /= total;
                result[i] = total > 0f ? sum : Matrix4x4.identity;
            }
            return result;
        }

        // In the middle of its own box, and of a size that somebody can handle.
        void Center()
        {
            Vector3 min = _vertices[0];
            Vector3 max = min;
            foreach (Vector3 vertex in _vertices)
            {
                min = Vector3.Min(min, vertex);
                max = Vector3.Max(max, vertex);
            }
            Vector3 size = max - min;
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (float.IsInfinity(longest) || longest <= 0f)
                throw new InvalidDataException("This model has no size.");
            float factor = longest > Longest || longest < Shortest ? 1f / longest : 1f;
            Vector3 middle = min + size * 0.5f;
            for (int i = 0; i < _vertices.Count; i++)
                _vertices[i] = (_vertices[i] - middle) * factor;
            _content.size = size * factor;
        }

        // ---- Looks

        ModelSurface ReadSurface(int? material, out Color color, out int uvSet, out Matrix4x4 uvPlace)
        {
            var surface = new ModelSurface { picture = ModelSurface.Palette, glowPicture = ModelSurface.Palette, color = Color.white, glow = Color.black };
            color = Color.white;
            uvSet = 0;
            uvPlace = Matrix4x4.identity;
            if (!material.HasValue)
                return surface;
            var data = (JObject)List("materials")[material.Value];
            var extensions = data["extensions"] as JObject;
            JToken look = data["pbrMetallicRoughness"];
            JToken factor = look?["baseColorFactor"];
            JToken texture = look?["baseColorTexture"];
            if (extensions?["KHR_materials_pbrSpecularGlossiness"] is JObject older)
            {
                factor = older["diffuseFactor"];
                texture = older["diffuseTexture"];
            }
            if (factor is JArray rgba)
                color = new Color((float)rgba[0], (float)rgba[1], (float)rgba[2], (float)rgba[3]);

            string alpha = data.Value<string>("alphaMode");
            surface.kind = alpha == "BLEND" ? ModelSurface.Kind.SeeThrough : alpha == "MASK" ? ModelSurface.Kind.Cutout
                : extensions?["KHR_materials_unlit"] != null ? ModelSurface.Kind.Unlit : ModelSurface.Kind.Opaque;
            surface.cutoff = surface.kind == ModelSurface.Kind.Cutout ? data.Value<float?>("alphaCutoff") ?? 0.5f : 0f;
            surface.twoSided = data.Value<bool?>("doubleSided") ?? false;
            if (surface.kind != ModelSurface.Kind.SeeThrough && surface.kind != ModelSurface.Kind.Cutout)
                color.a = 1f;

            surface.picture = ReadPicture(texture, ref surface, ref uvSet, ref uvPlace);
            if (surface.picture != ModelSurface.Palette)
                surface.color = InGamma(color);
            else if (surface.kind == ModelSurface.Kind.Cutout)
                surface.kind = color.a < surface.cutoff ? ModelSurface.Kind.SeeThrough : ModelSurface.Kind.Opaque;

            if (surface.kind == ModelSurface.Kind.Opaque && data["emissiveFactor"] is JArray glow)
            {
                float strength = extensions?["KHR_materials_emissive_strength"]?.Value<float?>("emissiveStrength") ?? 1f;
                surface.glow = new Color((float)glow[0], (float)glow[1], (float)glow[2]) * strength;
                surface.glow.a = 1f;
                if (surface.glow.maxColorComponent > 0f)
                {
                    int set = 0;
                    Matrix4x4 place = Matrix4x4.identity;
                    surface.glowPicture = ReadPicture(data["emissiveTexture"], ref surface, ref set, ref place);
                    // Its picture lies on the model as the other one does. Without that one it brings its own place,
                    // and then there is no room for a colour from the palette.
                    if (surface.glowPicture != ModelSurface.Palette && surface.picture == ModelSurface.Palette)
                        surface.glowPicture = ModelSurface.Palette;
                }
                else
                {
                    surface.glow = Color.black;
                }
            }
            return surface;
        }

        int ReadPicture(JToken info, ref ModelSurface surface, ref int uvSet, ref Matrix4x4 uvPlace)
        {
            if (!(info is JObject use) || !(use.Value<int?>("index") is int index))
                return ModelSurface.Palette;
            var texture = (JObject)List("textures")[index];
            if (!(texture.Value<int?>("source") is int source) || _content.pictures[source].Count == 0)
                return ModelSurface.Palette;
            if (texture.Value<int?>("sampler") is int sampler)
            {
                JToken how = List("samplers")[sampler];
                surface.clamps = how.Value<int?>("wrapS") == 33071 && how.Value<int?>("wrapT") == 33071;
                surface.isPixelated = how.Value<int?>("magFilter") == 9728;
            }
            uvSet = use.Value<int?>("texCoord") ?? 0;
            if (use["extensions"]?["KHR_texture_transform"] is JObject transform)
            {
                uvSet = transform.Value<int?>("texCoord") ?? uvSet;
                float turn = transform.Value<float?>("rotation") ?? 0f;
                Vector2 scale = transform["scale"] is JArray s ? new Vector2((float)s[0], (float)s[1]) : Vector2.one;
                Vector2 offset = transform["offset"] is JArray o ? new Vector2((float)o[0], (float)o[1]) : Vector2.zero;
                float cos = Mathf.Cos(turn);
                float sin = Mathf.Sin(turn);
                uvPlace = Matrix4x4.identity;
                uvPlace.m00 = cos * scale.x;
                uvPlace.m01 = sin * scale.y;
                uvPlace.m10 = -sin * scale.x;
                uvPlace.m11 = cos * scale.y;
                uvPlace.m03 = offset.x;
                uvPlace.m13 = offset.y;
            }
            return source;
        }

        // Empty for a kind that Unity cannot open, or one that is too large.
        ArraySegment<byte> OpenPicture(JObject image)
        {
            ArraySegment<byte> data = default;
            if (image.Value<int?>("bufferView") is int view)
                data = OpenView(view, out _);
            else if (image.Value<string>("uri") is string uri)
                TryReadInline(uri, out data);
            bool shown = data.Array != null && PictureSize.TryRead(data, out int width, out int height)
                         && width <= MaxPictureSide && height <= MaxPictureSide;
            return shown ? data : default;
        }

        // Of the experience's own sort of colour, while those in the file are of light.
        static Color InGamma(Color color) =>
            new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(color.r)), Mathf.LinearToGammaSpace(Mathf.Clamp01(color.g)),
                Mathf.LinearToGammaSpace(Mathf.Clamp01(color.b)), Mathf.Clamp01(color.a));

        // coarse: from colours that change everywhere, of which there would be too many.
        int PaletteIndex(Color color, bool coarse = false)
        {
            Color32 shown = InGamma(color);
            if (coarse)
                shown = new Color32(Coarse(shown.r), Coarse(shown.g), Coarse(shown.b), shown.a);
            int key = shown.r << 24 | shown.g << 16 | shown.b << 8 | shown.a;
            if (_colors.TryGetValue(key, out int index))
                return index;
            index = _palette.Count;
            _colors.Add(key, index);
            _palette.Add(shown);
            return index;
        }

        static byte Coarse(byte value) => (byte)((value >> 3) * 255 / 31);

        void FinishPalette()
        {
            if (_palette.Count == 0)
                return;
            int height = Mathf.NextPowerOfTwo((_palette.Count + PaletteWidth - 1) / PaletteWidth);
            foreach ((int start, int end) in _painted)
            {
                for (int i = start; i < end; i++)
                {
                    int index = (int)_uvs[i].x;
                    _uvs[i] = new Vector2((index % PaletteWidth + 0.5f) / PaletteWidth, (index / PaletteWidth + 0.5f) / height);
                }
            }
            _content.palette = new Color32[PaletteWidth * height];
            _palette.CopyTo(_content.palette);
        }

        float[] ReadColors(JObject attributes, int count, out int components)
        {
            components = 0;
            if (!(attributes.Value<int?>("COLOR_0") is int index))
                return null;
            components = List("accessors")[index].Value<string>("type") == "VEC4" ? 4 : 3;
            float[] read = ReadFloats(index, components);
            if (read.Length != count * components)
                throw new InvalidDataException("This model is damaged.");
            // Exporters add white ones that say nothing.
            bool any = false;
            for (int i = 0; i < read.Length && !any; i++)
                any = i % components < 3 && read[i] < 0.996f;
            if (!any)
                return null;
            if (components == 3)
                return read;
            var colors = new float[count * 3];
            for (int i = 0; i < count; i++)
                Array.Copy(read, i * 4, colors, i * 3, 3);
            return colors;
        }

        static Color MeanColor(float[] colors, int a, int b, int c)
        {
            float Mean(int channel) => (colors[a * 3 + channel] + colors[b * 3 + channel] + colors[c * 3 + channel]) / 3f;
            return new Color(Mean(0), Mean(1), Mean(2), 1f);
        }

        // ---- Numbers

        float[] ReadOptional(JObject attributes, string name, int components, int count)
        {
            if (!(attributes.Value<int?>(name) is int index))
                return null;
            float[] read = ReadFloats(index, components);
            return read.Length == count * components ? read : throw new InvalidDataException("This model is damaged.");
        }

        float[] ReadFloats(int accessor, int components)
        {
            Open(accessor, components, out JObject data, out int count, out int kind, out bool normalized);
            var read = new float[count * components];
            Visit(data, count, components, kind, (i, at) => read[i] = ReadFloat(at, kind, normalized));
            return read;
        }

        int[] ReadWhole(int accessor, int components)
        {
            Open(accessor, components, out JObject data, out int count, out int kind, out _);
            var read = new int[count * components];
            Visit(data, count, components, kind, (i, at) => read[i] = ReadInt(at, kind));
            return read;
        }

        void Open(int accessor, int components, out JObject data, out int count, out int kind, out bool normalized)
        {
            data = (JObject)List("accessors")[accessor];
            count = data.Value<int>("count");
            kind = data.Value<int>("componentType");
            normalized = data.Value<bool?>("normalized") ?? false;
            string type = components == 1 ? "SCALAR" : components == 16 ? "MAT4" : "VEC" + components;
            if (data.Value<string>("type") != type || count < 0)
                throw new InvalidDataException("This model is damaged.");
            if ((long)count * components > (long)MaxTriangles * 3)
                throw new InvalidDataException("This model is too large.");
        }

        delegate void Reader(int index, (byte[] Data, int Offset) at);

        void Visit(JObject accessor, int count, int components, int kind, Reader read)
        {
            // Without any data everything is 0, apart from what the list of exceptions says.
            if (accessor.Value<int?>("bufferView") is int view)
                Visit(view, accessor.Value<int?>("byteOffset") ?? 0, count, components, kind, null, read);
            if (!(accessor["sparse"] is JObject sparse))
                return;
            int changed = sparse.Value<int>("count");
            if (changed < 0 || changed > count)
                throw new InvalidDataException("This model is damaged.");
            var which = new int[changed];
            JToken indices = sparse["indices"];
            int indexKind = indices.Value<int>("componentType");
            Visit(indices.Value<int>("bufferView"), indices.Value<int?>("byteOffset") ?? 0, changed, 1, indexKind, null, (i, at) => which[i] = ReadInt(at, indexKind));
            foreach (int index in which)
            {
                if (index < 0 || index >= count)
                    throw new InvalidDataException("This model is damaged.");
            }
            JToken values = sparse["values"];
            Visit(values.Value<int>("bufferView"), values.Value<int?>("byteOffset") ?? 0, changed, components, kind, which, read);
        }

        // which: the places the values belong to, when they are not in order.
        void Visit(int view, long offset, int count, int components, int kind, int[] which, Reader read)
        {
            ArraySegment<byte> bytes = OpenView(view, out int stride);
            int size = SizeOf(kind);
            if (stride == 0)
                stride = size * components;
            if (count == 0)
                return;
            if (offset < 0 || stride < 0 || offset + (long)(count - 1) * stride + size * components > bytes.Count)
                throw new InvalidDataException("This model is damaged.");
            long start = bytes.Offset + offset;
            for (int i = 0; i < count; i++)
            {
                int target = (which != null ? which[i] : i) * components;
                for (int c = 0; c < components; c++)
                    read(target + c, (bytes.Array, (int)(start + (long)i * stride + c * size)));
            }
        }

        ArraySegment<byte> OpenView(int index, out int stride)
        {
            var view = (JObject)List("bufferViews")[index];
            ArraySegment<byte> buffer = _buffers[view.Value<int>("buffer")];
            long offset = view.Value<long?>("byteOffset") ?? 0;
            long length = view.Value<long>("byteLength");
            stride = view.Value<int?>("byteStride") ?? 0;
            if (buffer.Array == null || offset < 0 || length < 0 || offset + length > buffer.Count)
                throw new InvalidDataException("This model is damaged.");
            return new ArraySegment<byte>(buffer.Array, (int)(buffer.Offset + offset), (int)length);
        }

        static int SizeOf(int kind)
        {
            switch (kind)
            {
                case 5120:
                case 5121:
                    return 1;
                case 5122:
                case 5123:
                    return 2;
                case 5125:
                case 5126:
                    return 4;
                default:
                    throw new InvalidDataException("This model is damaged.");
            }
        }

        static float ReadFloat((byte[] Data, int Offset) at, int kind, bool normalized)
        {
            if (kind == 5126)
                return BitConverter.ToSingle(at.Data, at.Offset);
            int value = ReadInt(at, kind);
            if (!normalized)
                return value;
            float most = kind == 5120 ? 127f : kind == 5121 ? 255f : kind == 5122 ? 32767f : kind == 5123 ? 65535f : 1f;
            return Mathf.Max(value / most, -1f);
        }

        static int ReadInt((byte[] Data, int Offset) at, int kind)
        {
            switch (kind)
            {
                case 5120:
                    return (sbyte)at.Data[at.Offset];
                case 5121:
                    return at.Data[at.Offset];
                case 5122:
                    return BitConverter.ToInt16(at.Data, at.Offset);
                case 5123:
                    return BitConverter.ToUInt16(at.Data, at.Offset);
                case 5125:
                    uint value = BitConverter.ToUInt32(at.Data, at.Offset);
                    return value <= int.MaxValue ? (int)value : throw new InvalidDataException("This model is damaged.");
                default:
                    throw new InvalidDataException("This model is damaged.");
            }
        }
    }
}
