using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace VrBaseline.Tests.Experiences
{
    // Makes small .glb files, so no test needs one from outside.
    sealed class GlbWriter
    {
        readonly MemoryStream _binary = new MemoryStream();

        public JObject Json { get; } = new JObject
        {
            ["asset"] = new JObject { ["version"] = "2.0" },
            ["scene"] = 0,
            ["scenes"] = new JArray(new JObject { ["nodes"] = new JArray() }),
            ["nodes"] = new JArray(),
            ["meshes"] = new JArray(),
            ["accessors"] = new JArray(),
            ["bufferViews"] = new JArray(),
            ["materials"] = new JArray(),
            ["images"] = new JArray(),
            ["textures"] = new JArray(),
        };

        // A box of this size with its lowest corner at the origin, four points to a side.
        public static GlbWriter Box(float x, float y, float z, JObject material = null)
        {
            var writer = new GlbWriter();
            writer.AddNode(writer.AddBox(x, y, z, material != null ? writer.Add("materials", material) : (int?)null));
            return writer;
        }

        public int Add(string list, JToken value)
        {
            var array = (JArray)Json[list];
            array.Add(value);
            return array.Count - 1;
        }

        public JObject AddNode(int mesh, bool root = true)
        {
            var node = new JObject { ["mesh"] = mesh };
            int index = Add("nodes", node);
            if (root)
                ((JArray)Json["scenes"][0]["nodes"]).Add(index);
            return node;
        }

        public int AddBox(float x, float y, float z, int? material = null)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var order = new List<int>();
            var size = new Vector3(x, y, z);
            for (int side = 0; side < 6; side++)
            {
                int axis = side / 2;
                Vector3 normal = Vector3.zero;
                normal[axis] = side % 2 == 0 ? 1f : -1f;
                Vector3 right = Vector3.zero;
                right[(axis + 1) % 3] = 1f;
                Vector3 up = Vector3.Cross(normal, right);
                int first = points.Count;
                foreach ((float a, float b) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) })
                {
                    points.Add(Vector3.Scale((normal + right * a + up * b + Vector3.one) * 0.5f, size));
                    normals.Add(normal);
                    uvs.Add(new Vector2((a + 1f) * 0.5f, (b + 1f) * 0.5f));
                }
                order.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
            }
            return AddMesh(points, normals, uvs, order, material);
        }

        public int AddMesh(List<Vector3> points, List<Vector3> normals, List<Vector2> uvs, List<int> order, int? material = null)
        {
            var attributes = new JObject { ["POSITION"] = AddVectors(points) };
            if (normals != null)
                attributes["NORMAL"] = AddVectors(normals);
            if (uvs != null)
                attributes["TEXCOORD_0"] = AddAccessor("VEC2", 5126, uvs.Count, writer => uvs.ForEach(uv => { writer.Write(uv.x); writer.Write(uv.y); }));
            var primitive = new JObject { ["attributes"] = attributes };
            if (order != null)
                primitive["indices"] = AddAccessor("SCALAR", 5123, order.Count, writer => order.ForEach(i => writer.Write((ushort)i)));
            if (material.HasValue)
                primitive["material"] = material.Value;
            return Add("meshes", new JObject { ["primitives"] = new JArray(primitive) });
        }

        public int AddVectors(List<Vector3> vectors) =>
            AddAccessor("VEC3", 5126, vectors.Count, writer => vectors.ForEach(v => { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); }));

        public int AddAccessor(string type, int componentType, int count, Action<BinaryWriter> write) => Add("accessors",
            new JObject { ["bufferView"] = AddView(write), ["componentType"] = componentType, ["count"] = count, ["type"] = type });

        public int AddView(Action<BinaryWriter> write)
        {
            while (_binary.Length % 4 != 0)
                _binary.WriteByte(0);
            long start = _binary.Length;
            using (var writer = new BinaryWriter(_binary, Encoding.UTF8, true))
                write(writer);
            return Add("bufferViews", new JObject { ["buffer"] = 0, ["byteOffset"] = start, ["byteLength"] = _binary.Length - start });
        }

        // A picture of one colour, and what a material says to use it.
        public JObject AddPicture(Color32 color, int size = 8)
        {
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            Array.Fill(pixels, color);
            picture.SetPixels32(pixels);
            byte[] png = picture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(picture);
            int image = Add("images", new JObject { ["mimeType"] = "image/png", ["bufferView"] = AddView(writer => writer.Write(png)) });
            return new JObject { ["index"] = Add("textures", new JObject { ["source"] = image }) };
        }

        public byte[] Write()
        {
            Json["buffers"] = new JArray(new JObject { ["byteLength"] = _binary.Length });
            byte[] json = Encoding.UTF8.GetBytes(Json.ToString(Formatting.None));
            using var file = new MemoryStream();
            using var writer = new BinaryWriter(file);
            int jsonLength = (json.Length + 3) / 4 * 4;
            int binaryLength = (int)(_binary.Length + 3) / 4 * 4;
            writer.Write(0x46546C67);
            writer.Write(2);
            writer.Write(12 + 8 + jsonLength + 8 + binaryLength);
            writer.Write(jsonLength);
            writer.Write(0x4E4F534A);
            writer.Write(json);
            for (int i = json.Length; i < jsonLength; i++)
                writer.Write((byte)' ');
            writer.Write(binaryLength);
            writer.Write(0x004E4942);
            writer.Write(_binary.ToArray());
            for (long i = _binary.Length; i < binaryLength; i++)
                writer.Write((byte)0);
            return file.ToArray();
        }
    }
}
