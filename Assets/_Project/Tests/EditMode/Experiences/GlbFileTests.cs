using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Models;

namespace VrBaseline.Tests.Experiences
{
    public class GlbFileTests
    {
        static void AreClose(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 1e-4f, $"expected {expected:F4} but was {actual:F4}");

        // Every side looks away from the middle, in the way Unity draws it.
        static void LooksOutward(ModelContent model)
        {
            foreach (int[] triangles in model.triangles)
            {
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = model.vertices[triangles[i]];
                    Vector3 b = model.vertices[triangles[i + 1]];
                    Vector3 c = model.vertices[triangles[i + 2]];
                    Vector3 side = Vector3.Cross(b - a, c - a);
                    Assert.Greater(Vector3.Dot(side, a + b + c), 0f, "turned inside out");
                    Assert.Greater(Vector3.Dot(side.normalized, model.normals[triangles[i]]), 0.99f, "lit from the wrong side");
                }
            }
        }

        [Test]
        public void BoxIsCentredAndLooksOutward()
        {
            ModelContent model = GlbFile.Read(GlbWriter.Box(1f, 2f, 3f).Write());

            AreClose(new Vector3(1f, 2f, 3f), model.size);
            Assert.AreEqual(12, model.CountTriangles());
            Assert.AreEqual(1, model.surfaces.Count);
            foreach (Vector3 vertex in model.vertices)
                AreClose(model.size * 0.5f, new Vector3(Mathf.Abs(vertex.x), Mathf.Abs(vertex.y), Mathf.Abs(vertex.z)));
            LooksOutward(model);
        }

        // Unity's left is on the other side of what is in the file; its front stays the front.
        [Test]
        public void LeftStaysLeft()
        {
            var writer = new GlbWriter();
            int mesh = writer.AddBox(1f, 1f, 1f);
            writer.AddNode(mesh);
            writer.AddNode(writer.AddBox(1f, 1f, 1f, writer.Add("materials", new JObject { ["doubleSided"] = true })))["translation"] = new JArray(4f, 0f, 2f);

            ModelContent model = GlbFile.Read(writer.Write());

            int moved = model.surfaces.FindIndex(surface => surface.twoSided);
            Vector3 middle = Vector3.zero;
            foreach (int i in model.triangles[moved])
                middle += model.vertices[i] / model.triangles[moved].Length;
            AreClose(new Vector3(-2f, 0f, 1f), middle);
        }

        [Test]
        public void PlacesOfNodesAddUpAlsoMirrored()
        {
            var writer = new GlbWriter();
            int mesh = writer.AddBox(1f, 1f, 1f);
            var child = writer.AddNode(mesh, false);
            child["scale"] = new JArray(-1f, 2f, 1f);
            var parent = new JObject { ["children"] = new JArray(0), ["rotation"] = new JArray(0f, 0f, Mathf.Sin(Mathf.PI / 4f), Mathf.Cos(Mathf.PI / 4f)) };
            ((JArray)writer.Json["scenes"][0]["nodes"]).Add(writer.Add("nodes", parent));

            ModelContent model = GlbFile.Read(writer.Write());

            AreClose(new Vector3(2f, 1f, 1f), model.size);
            LooksOutward(model);
        }

        [Test]
        public void WithoutNormalsSidesAreFlat()
        {
            var points = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, -1f), new Vector3(0f, 1f, 0f) };
            var writer = new GlbWriter();
            writer.AddNode(writer.AddMesh(points, null, null, new List<int> { 0, 2, 1, 0, 1, 3, 0, 3, 2, 1, 2, 3 }));

            ModelContent model = GlbFile.Read(writer.Write());

            Assert.AreEqual(12, model.vertices.Length);
            foreach (Vector3 normal in model.normals)
                Assert.AreEqual(1f, normal.magnitude, 1e-4f);
        }

        [Test]
        public void ColorsWithoutPicturesAreDrawnTogether()
        {
            var writer = new GlbWriter();
            foreach (JArray color in new[] { new JArray(1f, 0f, 0f, 1f), new JArray(0f, 0f, 1f, 1f), new JArray(0f, 1f, 0f, 1f) })
                writer.AddNode(writer.AddBox(1f, 1f, 1f, writer.Add("materials", new JObject { ["pbrMetallicRoughness"] = new JObject { ["baseColorFactor"] = color } })));

            ModelContent model = GlbFile.Read(writer.Write());

            Assert.AreEqual(1, model.surfaces.Count);
            Color32[] colors = model.uvs.Select(uv => model.palette[(int)(uv.x * GlbFile.PaletteWidth)]).Distinct().ToArray();
            CollectionAssert.AreEquivalent(new[] { new Color32(255, 0, 0, 255), new Color32(0, 0, 255, 255), new Color32(0, 255, 0, 255) }, colors);
        }

        [Test]
        public void EachPictureIsASurface()
        {
            var writer = new GlbWriter();
            JObject red = writer.AddPicture(Color.red);
            JObject blue = writer.AddPicture(Color.blue);
            foreach ((JObject picture, string alpha) in new[] { (red, "OPAQUE"), (blue, "MASK"), (blue, "BLEND") })
                writer.AddNode(writer.AddBox(1f, 1f, 1f, writer.Add("materials", new JObject
                    { ["alphaMode"] = alpha, ["pbrMetallicRoughness"] = new JObject { ["baseColorTexture"] = picture } })));

            ModelContent model = GlbFile.Read(writer.Write());

            CollectionAssert.AreEqual(new[] { ModelSurface.Kind.Opaque, ModelSurface.Kind.Cutout, ModelSurface.Kind.SeeThrough }, model.surfaces.Select(surface => surface.kind));
            CollectionAssert.AreEqual(new[] { 0, 1, 1 }, model.surfaces.Select(surface => surface.picture));
        }

        // From centimetres, or worse.
        [Test]
        public void AbsurdSizesBecomeAMetre()
        {
            AreClose(new Vector3(1f, 0.5f, 0.5f), GlbFile.Read(GlbWriter.Box(5000f, 2500f, 2500f).Write()).size);
            AreClose(new Vector3(1f, 0.5f, 0.5f), GlbFile.Read(GlbWriter.Box(0.002f, 0.001f, 0.001f).Write()).size);
        }

        [Test]
        public void NodeInsideOfItselfEnds()
        {
            GlbWriter writer = GlbWriter.Box(1f, 1f, 1f);
            writer.Json["nodes"][0]["children"] = new JArray(0);
            Assert.AreEqual(12, GlbFile.Read(writer.Write()).CountTriangles());
        }

        // What falls keeps its corners, and something flat gets a thin box instead.
        [Test]
        public void HullIsAsLargeAsTheModel()
        {
            var points = new Vector3[5000];
            var random = new System.Random(3);
            var size = new Vector3(4f, 1f, 0.5f);
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector3(((float)random.NextDouble() - 0.5f) * size.x, ((float)random.NextDouble() - 0.5f) * size.y, ((float)random.NextDouble() - 0.5f) * size.z);
            for (int i = 0; i < 8; i++)
                points[i * 500] = ObjectBounds.Corner(new Bounds(Vector3.zero, size), i);

            Vector3[] hull = ModelHull.Find(points, size);

            Assert.LessOrEqual(hull.Length, 200);
            for (int i = 0; i < 8; i++)
                CollectionAssert.Contains(hull, points[i * 500]);

            Quaternion tilt = Quaternion.Euler(30f, 40f, 0f);
            Vector3[] sheet = points.Select(point => tilt * new Vector3(point.x, 0f, point.z)).ToArray();
            Assert.IsNull(ModelHull.Find(sheet, new Vector3(3f, 2f, 3f)));
            Assert.IsNull(ModelHull.Find(new[] { Vector3.zero, Vector3.one, Vector3.one * 2f }, Vector3.one * 2f));
        }

        static void Refuses(Action<GlbWriter> damage, string says = null)
        {
            GlbWriter writer = GlbWriter.Box(1f, 1f, 1f);
            damage(writer);
            var exception = Assert.Throws<InvalidDataException>(() => GlbFile.Read(writer.Write()));
            if (says != null)
                StringAssert.Contains(says, exception.Message);
        }

        [Test]
        public void NothingOutsideOfTheFileIsRead()
        {
            Refuses(writer => writer.Json["accessors"][0]["count"] = 1000);
            Refuses(writer => writer.Json["accessors"][0]["count"] = -1);
            Refuses(writer => writer.Json["accessors"][0]["count"] = int.MaxValue);
            Refuses(writer => writer.Json["accessors"][0]["byteOffset"] = -4);
            Refuses(writer => writer.Json["bufferViews"][0]["byteOffset"] = 1 << 30);
            Refuses(writer => writer.Json["bufferViews"][0]["byteLength"] = long.MaxValue);
            Refuses(writer => writer.Json["bufferViews"][0]["byteStride"] = -12);
            Refuses(writer => writer.Json["bufferViews"][0]["byteStride"] = 4096);
            Refuses(writer => writer.Json["nodes"][0]["mesh"] = 7);
            Refuses(writer => writer.Json["scene"] = -1);
            // Points that are not there.
            Refuses(writer => writer.Json["accessors"][0]["count"] = 3);
        }

        [Test]
        public void SaysWhatIsWrong()
        {
            Refuses(writer => writer.Json["extensionsRequired"] = new JArray("KHR_draco_mesh_compression"), "compress");
            Refuses(writer => writer.Json["scenes"][0]["nodes"] = new JArray(), "no surface");
            StringAssert.Contains(".glb", Assert.Throws<InvalidDataException>(() => GlbFile.Read(new byte[100])).Message);
            byte[] cut = GlbWriter.Box(1f, 1f, 1f).Write();
            Assert.Throws<InvalidDataException>(() => GlbFile.Read(cut.Take(cut.Length / 2).ToArray()));
        }

        // Whatever is wrong with a file, it only ever is a file that cannot be read.
        [Test]
        public void RandomDamageNeverDoesAnythingElse()
        {
            byte[] whole = GlbWriter.Box(1f, 1f, 1f).Write();
            var random = new System.Random(5);
            for (int round = 0; round < 1500; round++)
            {
                var damaged = (byte[])whole.Clone();
                for (int i = 0; i < 1 + round % 4; i++)
                    damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
                try
                {
                    GlbFile.Read(damaged);
                }
                catch (InvalidDataException)
                {
                }
            }
        }
    }
}
