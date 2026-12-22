using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class VrbFileTests
    {
        static ExperiencePackage Sample()
        {
            var package = new ExperiencePackage
            {
                manifest = new ExperienceManifest
                {
                    id = "abc", name = "Çatı Yürüyüşü", author = "Ada", authorId = "ada-id", description = "Walk.",
                    remixOf = new RemixSource { id = "org", name = "Plank Walk", author = "VrBaseline" },
                },
                data = new ExperienceData { name = "Roof", settings = new ExperienceSettings() },
                cover = new byte[] { 0xFF, 0xD8, 1, 2, 3 },
            };
            package.manifest.behaviours["grabbable"] = 1;
            package.data.spawn.position = new Vector3(1f, 2f, 3f);
            package.data.environment.fog = true;
            package.data.settings.player.gravity = false;
            package.data.objects["ball"] = new JObject { ["template"] = "ball" };
            package.data.templates["mine"] = new JObject { ["template"] = "ball", ["unknownField"] = 5 };
            return package;
        }

        static MemoryStream Save(ExperiencePackage package)
        {
            var stream = new MemoryStream();
            VrbFile.Write(stream, package);
            stream.Position = 0;
            return stream;
        }

        static MemoryStream Zip(params (string name, string content)[] entries)
        {
            var stream = new MemoryStream();
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                foreach ((string name, string content) in entries)
                {
                    using Stream entry = archive.CreateEntry(name).Open();
                    byte[] bytes = Encoding.UTF8.GetBytes(content);
                    entry.Write(bytes, 0, bytes.Length);
                }
            }
            stream.Position = 0;
            return stream;
        }

        [Test]
        public void RoundTripKeepsEverything()
        {
            ExperiencePackage before = Sample();

            ExperiencePackage after = VrbFile.Read(Save(before));

            Assert.AreEqual(ExperienceJson.Write(before.manifest), ExperienceJson.Write(after.manifest));
            Assert.AreEqual(ExperienceJson.Write(before.data), ExperienceJson.Write(after.data));
            CollectionAssert.AreEqual(before.cover, after.cover);
        }

        [Test]
        public void HeaderIsReadWithoutTheExperience()
        {
            ExperiencePackage header = VrbFile.ReadHeader(Save(Sample()));

            Assert.AreEqual("Çatı Yürüyüşü", header.manifest.name);
            Assert.IsNotNull(header.cover);
            Assert.IsNull(header.data);
        }

        [Test]
        public void FileWithoutNewerFieldsGetsDefaults()
        {
            ExperiencePackage package = VrbFile.Read(Zip(("manifest.json", "{}"), ("experience.json", "{}")));

            Assert.AreEqual(-20f, package.data.spawn.resetHeight);
            Assert.AreEqual(SkyKind.Daylight, package.data.environment.sky);
            Assert.IsNull(package.cover);
        }

        [Test]
        public void DamagedFilesAreRefused()
        {
            Assert.Throws<InvalidDataException>(() => VrbFile.Read(new MemoryStream(Encoding.UTF8.GetBytes("not a zip"))));
            Assert.Throws<InvalidDataException>(() => VrbFile.Read(new MemoryStream()));
            Assert.Throws<InvalidDataException>(() => VrbFile.Read(Zip(("experience.json", "{}"))));
            Assert.Throws<InvalidDataException>(() => VrbFile.Read(Zip(("manifest.json", "{}"))));
            Assert.Throws<InvalidDataException>(() => VrbFile.Read(Zip(("manifest.json", "{"), ("experience.json", "{}"))));
            Assert.Throws<InvalidDataException>(() => VrbFile.Read(Zip(("manifest.json", "{\"format\":\"x\"}"), ("experience.json", "{}"))));
            Assert.Throws<InvalidDataException>(() => VrbFile.Read(Zip(("manifest.json", "{}"), ("experience.json", "{\"objects\":[1]}"))));
        }

        [Test]
        public void NewerFilesSaySo()
        {
            Assert.Throws<NotSupportedException>(() => VrbFile.ReadHeader(Zip(("manifest.json", "{\"format\":99}"))));
            Assert.Throws<NotSupportedException>(() =>
                VrbFile.Read(Zip(("manifest.json", "{}"), ("experience.json", "{\"format\":99}"))));
        }

        // A small file can unpack into gigabytes.
        [Test]
        public void OversizedEntriesAreRefused() =>
            Assert.Throws<InvalidDataException>(() =>
                VrbFile.ReadHeader(Zip(("manifest.json", new string(' ', VrbFile.MaxManifestBytes + 1)))));

        [Test]
        public void TooManyObjectsAreRefused()
        {
            ExperiencePackage package = Sample();
            for (int i = 0; i <= VrbFile.MaxObjects; i++)
                package.data.objects["o" + i] = new JObject();

            Assert.Throws<InvalidDataException>(() => VrbFile.Read(Save(package)));
        }

        [Test]
        public void NamesAreCleaned()
        {
            ExperiencePackage package = Sample();
            package.manifest.name = " A\nB" + new string('x', 200);

            string name = VrbFile.ReadHeader(Save(package)).manifest.name;

            StringAssert.StartsWith("A B", name);
            Assert.LessOrEqual(name.Length, 60);
        }

        // Ten templates of ten parts each, nested: 10^10 parts from a few lines of text.
        [Test]
        public void MultiplyingTemplatesAreRefused()
        {
            var data = new ExperienceData();
            for (int level = 0; level < 10; level++)
            {
                var children = new JObject();
                for (int i = 0; i < 10; i++)
                    children["c" + i] = new JObject { ["template"] = "t" + (level + 1) };
                data.templates["t" + level] = new JObject { ["children"] = children };
            }
            data.templates["t10"] = new JObject();

            Assert.Throws<InvalidOperationException>(() => new TemplateResolver(data.templates).ResolveTemplate("t0"));
        }
    }
}
