using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Models;
using VrBaseline.Player;

namespace VrBaseline.Tests.Experiences
{
    public class ModelTests
    {
        string _place;
        GameObject _root;
        ObjectPalette _palette;
        ModelStore _models;

        [SetUp]
        public void SetUp()
        {
            _place = Path.Combine(Path.GetTempPath(), "VrBaselineTests-" + Guid.NewGuid().ToString("N"));
            _root = new GameObject("Root");
            _palette = AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
            _models = new ModelStore(Path.Combine(_place, "Models"), CancellationToken.None);
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_root);
            _models.KeepOnly(new HashSet<string>());
            if (Directory.Exists(_place))
                Directory.Delete(_place, true);
        }

        ExperienceObject Build(ObjectData data, bool editing = false)
        {
            var platform = ExperienceJson.ParseFile<TemplateLibrary>(File.ReadAllText(Path.Combine(Application.streamingAssetsPath, "Templates/platform.json"))).templates;
            return new ObjectBuilder(new TemplateResolver(platform), _palette, _root.transform, editing) { Models = _models }.Build("thing", data);
        }

        static ObjectData Data(params string[] behaviours)
        {
            var data = new ObjectData { shape = ObjectShape.Model, model = "box", size = new Vector3(2f, 2f, 6f) };
            foreach (string behaviour in behaviours)
                data.behaviours[behaviour] = new BehaviourData();
            return data;
        }

        static Transform ShapeOf(ExperienceObject built) => built.transform.Find("Shape");

        [Test]
        public void ModelIsAsLargeAsItsData()
        {
            _models.Add("box", GlbWriter.Box(1f, 2f, 3f).Write());

            ExperienceObject built = Build(Data());

            Assert.AreEqual(new Vector3(2f, 1f, 2f), ShapeOf(built).localScale);
            built.gameObject.SetActive(true);
            Assert.IsTrue(ObjectBounds.TryMeasure(built.transform, out Bounds bounds));
            Assert.Less(Vector3.Distance(new Vector3(2f, 2f, 6f), bounds.size), 1e-3f);
        }

        // The player can walk into a house that stands, but Unity cannot let one fall that is hollow.
        [Test]
        public void OnlyWhatStandsKeepsItsHollows()
        {
            _models.Add("box", GlbWriter.Box(1f, 2f, 3f).Write());

            Assert.IsFalse(ShapeOf(Build(Data())).GetComponent<MeshCollider>().convex);
            Assert.IsTrue(ShapeOf(Build(Data("physical"))).GetComponent<MeshCollider>().convex);
            Assert.IsTrue(ShapeOf(Build(Data("grabbable"))).GetComponent<MeshCollider>().convex);
            Assert.IsTrue(ShapeOf(Build(Data("physical"), true)).GetComponent<MeshCollider>().convex);
            Assert.IsFalse(ShapeOf(Build(Data(), true)).GetComponent<MeshCollider>().convex);

            ObjectData whole = Data("physical");
            whole.shape = ObjectShape.Cube;
            whole.children["part"] = Data();
            Assert.IsTrue(Build(whole).FindPart("part").transform.Find("Shape").GetComponent<MeshCollider>().convex);
        }

        [Test]
        public void WithoutItsFileThereIsABox()
        {
            _models.Open(null);
            ObjectData data = Data();
            data.model = "";
            Assert.IsNotNull(ShapeOf(Build(data)).GetComponent<BoxCollider>());

            var builder = new ObjectBuilder(new TemplateResolver(new Dictionary<string, JObject>()), _palette, _root.transform);
            Transform shape = ShapeOf(builder.Build("gone", Data()));
            Assert.IsNotNull(shape.GetComponent<BoxCollider>());
            Assert.AreEqual(new Vector3(2f, 2f, 6f), shape.localScale);
        }

        [Test]
        public void ColorTintsAndWhiteLeavesItAlone()
        {
            var writer = new GlbWriter();
            JObject picture = writer.AddPicture(Color.white);
            writer.AddNode(writer.AddBox(1f, 1f, 1f, writer.Add("materials", new JObject
                { ["pbrMetallicRoughness"] = new JObject { ["baseColorTexture"] = picture, ["baseColorFactor"] = new JArray(1f, 0f, 0f, 1f) } })));
            writer.AddNode(writer.AddBox(1f, 1f, 1f, writer.Add("materials", new JObject { ["alphaMode"] = "MASK", ["pbrMetallicRoughness"] = new JObject { ["baseColorTexture"] = picture } })));
            _models.Add("box", writer.Write());
            ObjectData data = Data();

            Material[] plain = ShapeOf(Build(data)).GetComponent<MeshRenderer>().sharedMaterials;
            data.color = Color.gray;
            Material[] tinted = ShapeOf(Build(data)).GetComponent<MeshRenderer>().sharedMaterials;
            data.material = "wood";
            Material[] named = ShapeOf(Build(data)).GetComponent<MeshRenderer>().sharedMaterials;

            Assert.AreEqual(2, plain.Length);
            Assert.AreEqual(Color.red, plain[0].GetColor("_BaseColor"));
            Assert.IsNotNull(plain[0].GetTexture("_BaseMap"));
            Assert.IsTrue(plain[1].IsKeywordEnabled("_ALPHATEST_ON"));
            Assert.AreEqual(0.5f, tinted[0].GetColor("_BaseColor").r, 0.01f);
            Assert.AreSame(_palette.Get("wood", Color.white), named[0]);
            Assert.AreSame(named[0], named[1]);
        }

        // ---- Names

        [Test]
        public void SameNameIsNotTheSameModel()
        {
            byte[] mine = GlbWriter.Box(1f, 1f, 1f).Write();
            byte[] theirs = GlbWriter.Box(2f, 1f, 1f).Write();
            string id = ModelNames.IdFor("Old Chair", mine);

            Assert.AreNotEqual(id, ModelNames.IdFor("Old Chair", theirs));
            Assert.AreEqual("old-chair", ModelNames.BaseOf(id));
            Assert.AreEqual("Old chair", ModelNames.TitleOf(id));
            Assert.AreEqual(id, ModelNames.IdFor(id, mine));
            Assert.AreEqual("big-chair", ModelNames.BaseOf("big-chair"));
        }

        static ExperiencePackage Package(params (string Id, byte[] File)[] models)
        {
            var package = new ExperiencePackage { data = new ExperienceData(), manifest = new ExperienceManifest { id = "x", name = "Level", authorId = "me" } };
            foreach ((string id, byte[] file) in models)
            {
                package.models[id] = file;
                package.data.objects["o" + package.data.objects.Count] = new JObject { ["shape"] = "Model", ["model"] = id };
            }
            return package;
        }

        static (string, byte[]) Named(string name, float width)
        {
            byte[] file = GlbWriter.Box(width, 1f, 1f).Write();
            return (ModelNames.IdFor(name, file), file);
        }

        static List<string> ModelsOf(ExperienceData data) => data.objects.Values.Select(node => node.Value<string>("model")).ToList();

        static void AreSame(ExperiencePackage before, ExperiencePackage after)
        {
            CollectionAssert.AreEqual(ModelsOf(before.data), ModelsOf(after.data));
            CollectionAssert.AreEquivalent(before.models.Keys, after.models.Keys);
            foreach (KeyValuePair<string, byte[]> model in before.models)
                CollectionAssert.AreEqual(model.Value, after.models[model.Key]);
        }

        [Test]
        public void ModelsTravelInsideTheFile()
        {
            ExperiencePackage before = Package(Named("chair", 1f), Named("chair", 2f), Named("house", 3f));
            before.data.templates["table"] = new JObject { ["children"] = new JObject { ["top"] = new JObject { ["model"] = before.models.Keys.First() } } };
            using var stream = new MemoryStream();
            VrbFile.Write(stream, before);
            stream.Position = 0;

            ExperiencePackage after = VrbFile.Read(stream);

            AreSame(before, after);
            Assert.AreEqual(before.models.Keys.First(), (string)after.data.templates["table"]["children"]["top"]["model"]);
        }

        [Test]
        public void FilesHaveNamesForPeople()
        {
            ExperiencePackage package = Package(Named("chair", 1f), Named("chair", 2f), Named("house", 3f));
            // It is missing; the other house must not take its place.
            package.data.objects["gone"] = new JObject { ["model"] = "house" };

            List<(string Name, byte[] Content)> files = VrbFile.Compose(package, (_, _) => true);

            string[] ids = package.models.Keys.ToArray();
            CollectionAssert.AreEquivalent(new[] { "manifest.json", "experience.json", "models/chair.glb", $"models/{ids[1]}.glb", $"models/{ids[2]}.glb" }, files.Select(file => file.Name));
            // What is open stays as it is.
            Assert.AreEqual(ids[0], (string)package.data.objects["o0"]["model"]);
        }

        // ---- Folders

        ExperienceLibrary Library() => new ExperienceLibrary(Path.Combine(_place, "Experiences"), new PlayerProfile { id = "me", name = "Me" });

        [Test]
        public void ExperienceCanLieOpenInAFolderAndGoBack()
        {
            ExperienceLibrary library = Library();
            ExperiencePackage before = Package(Named("chair", 1f), Named("house", 3f));
            string file = library.SaveNew(before);

            string folder = library.ConvertAt(file);

            Assert.IsTrue(File.Exists(Path.Combine(folder, "models", "chair.glb")));
            LibraryEntry entry = library.ScanFolder().Single();
            Assert.IsTrue(entry.IsFolder);
            Assert.AreEqual("Level", entry.Manifest.name);
            Assert.AreEqual(LibrarySource.Mine, entry.Source);

            string packed = library.ConvertAt(folder);

            Assert.AreEqual(file, packed);
            Assert.IsFalse(Directory.Exists(folder));
            Assert.AreEqual(2, Directory.GetFileSystemEntries(Path.Combine(library.Folder, "Deleted")).Length);
            using FileStream stream = File.OpenRead(packed);
            AreSame(before, VrbFile.Read(stream));
        }

        [Test]
        public void FolderMadeByHandIsMine()
        {
            ExperienceLibrary library = Library();
            string folder = Path.Combine(library.Folder, "My House");
            Directory.CreateDirectory(Path.Combine(folder, "models"));
            (string id, byte[] file) = Named("house", 3f);
            File.WriteAllBytes(Path.Combine(folder, "models", "House.glb"), file);
            File.WriteAllText(Path.Combine(folder, "experience.json"), "\uFEFF{\"objects\":{\"house\":{\"shape\":\"Model\",\"model\":\"house\"}}}");
            Directory.CreateDirectory(Path.Combine(library.Folder, "Holiday pictures"));

            LibraryEntry entry = library.ScanFolder().Single();
            ExperiencePackage package = LevelFolder.Read(folder, new ExperienceManifest());

            Assert.AreEqual("My House", entry.Manifest.name);
            Assert.AreEqual(LibrarySource.Mine, entry.Source);
            Assert.AreEqual(id, (string)package.data.objects["house"]["model"]);
            Assert.AreEqual(file, package.models[id]);
        }

        // Somebody may have put it there and not used it yet.
        [Test]
        public void SavingNeverReplacesAnotherModelInTheFolder()
        {
            string folder = Path.Combine(_place, "Level");
            (string _, byte[] theirs) = Named("chair", 5f);
            Directory.CreateDirectory(Path.Combine(folder, "models"));
            File.WriteAllBytes(Path.Combine(folder, "models", "chair.glb"), theirs);
            ExperiencePackage before = Package(Named("chair", 1f));

            LevelFolder.Write(folder, before);
            LevelFolder.Write(folder, before);

            CollectionAssert.AreEqual(theirs, File.ReadAllBytes(Path.Combine(folder, "models", "chair.glb")));
            Assert.AreEqual(2, Directory.GetFiles(Path.Combine(folder, "models")).Length);
            CollectionAssert.AreEqual(ModelsOf(before.data), ModelsOf(LevelFolder.Read(folder, new ExperienceManifest()).data));
        }

        [Test]
        public void DamagedFolderSaysSo()
        {
            ExperienceLibrary library = Library();
            string folder = Path.Combine(library.Folder, "Broken");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "experience.json"), "{\"objects\":[");
            Assert.Throws<InvalidDataException>(() => LevelFolder.Read(folder, new ExperienceManifest()));
            File.WriteAllText(Path.Combine(folder, "manifest.json"), "nonsense");
            Assert.IsNotNull(library.ScanFolder().Single().Error);
        }

        [Test]
        public void FolderIsRenamedWithItsExperience()
        {
            ExperienceLibrary library = Library();
            string folder = library.ConvertAt(library.SaveNew(Package(Named("chair", 1f))));

            string renamed = library.RenameFile(folder, "Better level");

            Assert.AreEqual("Better level", Path.GetFileName(renamed));
            Assert.IsFalse(Directory.Exists(folder));
            Assert.AreEqual("Better level", library.ScanFolder().Single().Manifest.name);
        }

        // ---- Keeping and choosing

        [Test]
        public void KeptModelsGoIntoThePlayersFolder()
        {
            (string first, byte[] one) = Named("chair", 1f);
            (string second, byte[] two) = Named("chair", 2f);
            _models.Open(new Dictionary<string, byte[]> { [first] = one, [second] = two });

            _models.Keep(new[] { first, second });
            _models.Keep(new[] { first, second });

            Assert.AreEqual(2, Directory.GetFiles(_models.Folder).Length);
            CollectionAssert.AreEquivalent(new[] { first, second }, _models.Known.Select(info => info.Id));
        }

        [Test]
        public void ModelsHaveATabOfTheirOwn()
        {
            string path = Path.Combine(_place, "Big chair.glb");
            Directory.CreateDirectory(_place);
            File.WriteAllBytes(path, GlbWriter.Box(100f, 50f, 50f).Write());
            string broken = Path.Combine(_place, "Broken.glb");
            File.WriteAllText(broken, "nonsense");
            var none = new Dictionary<string, JObject>();

            List<ObjectShelf.Section> without = ObjectShelf.Build(none, none, none, none, new List<ModelInfo>());
            ObjectShelf.Section section = ObjectShelf.Build(none, none, none, none, new[] { ModelInfo.ReadFile(path), ModelInfo.ReadFile(broken) })
                .Single(found => found.Title == ObjectShelf.Models);

            Assert.IsTrue(without.Exists(found => found.Title == ObjectShelf.Models));
            Assert.IsNull(section.Items[0].Problem);
            Assert.IsNotNull(section.Items[1].Problem);
            var placed = ExperienceJson.To<ObjectData>(section.Items[0].Object);
            Assert.AreEqual(ObjectShape.Model, placed.shape);
            Assert.AreEqual(new Vector3(1f, 0.5f, 0.5f), placed.size);
            Assert.AreEqual(Color.white, placed.color);
            Assert.IsNull(section.Items[0].Template);
        }

        [Test]
        public void AnyObjectCanGetTheLooksOfAModel()
        {
            SettingField field = ObjectProperties.FieldsOf(ObjectProperties.Group.Look, new ObjectData { shape = ObjectShape.Cube }, false, false)
                .Single(found => found.Name == "model");
            var data = new ObjectData { shape = ObjectShape.Sphere, color = Color.red, material = "wood", size = Vector3.one * 0.3f };

            ObjectProperties.Write(data, field, "chair", false);
            ObjectProperties.FitToModel(data, new Vector3(1f, 2f, 1f));

            Assert.AreEqual(ObjectShape.Model, data.shape);
            Assert.AreEqual(Color.white, data.color);
            Assert.AreEqual("", data.material);
            Assert.Less(Vector3.Distance(new Vector3(0.15f, 0.3f, 0.15f), data.size), 1e-5f);

            ObjectProperties.Write(data, field, "", false);
            Assert.AreEqual(ObjectShape.Cube, data.shape);
        }
    }
}
