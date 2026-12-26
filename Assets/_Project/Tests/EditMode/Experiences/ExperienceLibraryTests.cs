using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Tests.Experiences
{
    public class ExperienceLibraryTests
    {
        string _root;
        ExperienceLibrary _library;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "VrBaselineTests-" + Guid.NewGuid().ToString("N"));
            _library = new ExperienceLibrary(Path.Combine(_root, "Experiences"), new PlayerProfile { id = "me", name = "Me" });
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, true);
        }

        static ExperiencePackage Package(string name, string authorId) => new ExperiencePackage
        {
            manifest = new ExperienceManifest { id = name + "-id", name = name, author = "Someone", authorId = authorId },
            data = new ExperienceData { name = name },
        };

        static string ReadBuiltIn(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));

        [Test]
        public void DroppedFileShowsUpAndIsImported()
        {
            Assert.IsEmpty(_library.ScanFolder());
            string saved = _library.SaveNew(Package("Gift", "someone-else"));
            string dropped = Path.Combine(_library.Folder, "renamed by a friend.vrb");
            File.Move(saved, dropped);

            LibraryEntry entry = _library.ScanFolder().Single();

            Assert.AreEqual(LibrarySource.Imported, entry.Source);
            Assert.AreEqual("Gift", entry.Manifest.name);
            Assert.AreEqual(dropped, entry.Location);
            Assert.IsNull(entry.Error);
        }

        [Test]
        public void OwnFilesAreMine()
        {
            _library.SaveNew(Package("Own", "me"));
            Assert.AreEqual(LibrarySource.Mine, _library.ScanFolder().Single().Source);
        }

        [Test]
        public void SameNameNeverOverwrites()
        {
            string first = _library.SaveNew(Package("Roof", "me"));
            string second = _library.SaveNew(Package("Roof", "me"));

            Assert.AreNotEqual(first, second);
            Assert.AreEqual(2, _library.ScanFolder().Count);
            Assert.IsEmpty(Directory.GetFiles(_library.Folder, "*.tmp"));
        }

        [Test]
        public void BrokenFileIsShownAsBrokenBesideTheOthers()
        {
            _library.SaveNew(Package("Good", "me"));
            File.WriteAllText(Path.Combine(_library.Folder, "Bad.vrb"), "nonsense");

            List<LibraryEntry> entries = _library.ScanFolder();

            Assert.AreEqual(2, entries.Count);
            Assert.IsNotNull(entries.Single(e => e.Manifest.name == "Bad").Error);
            Assert.IsNull(entries.Single(e => e.Manifest.name == "Good").Error);
        }

        [Test]
        public void DeletedFileIsKeptAside()
        {
            _library.SaveNew(Package("Roof", "me"));

            _library.Delete(_library.ScanFolder().Single());

            Assert.IsEmpty(_library.ScanFolder());
            Assert.IsTrue(File.Exists(Path.Combine(_library.Folder, ExperienceLibrary.DeletedFolder, "Roof.vrb")));
        }

        [Test]
        public void CopyIsMineAndRemembersTheOriginalAuthor()
        {
            ExperienceManifest copy = _library.MakeCopy(Package("Roof", "someone-else"), "My Roof").manifest;

            Assert.AreEqual("me", copy.authorId);
            Assert.AreEqual("Me", copy.author);
            Assert.AreEqual("My Roof", copy.name);
            Assert.AreNotEqual("Roof-id", copy.id);
            Assert.AreEqual("Roof-id", copy.remixOf.id);
            Assert.AreEqual("Someone", copy.remixOf.author);
        }

        [Test]
        public void CopyOfOwnRemixKeepsTheFirstAuthor()
        {
            ExperiencePackage remix = _library.MakeCopy(Package("Roof", "someone-else"), "My Roof");

            ExperienceManifest second = _library.MakeCopy(remix, "My Roof 2").manifest;

            Assert.AreEqual("Roof-id", second.remixOf.id);
        }

        [Test]
        public void WhatWasBuiltFromAStartIsNoRemix()
        {
            ExperienceManifest given = Package("Room", "").manifest;
            given.description = "Four walls";
            var package = new ExperiencePackage { manifest = new ExperienceManifest { behaviours = { ["spin"] = 1 } }, data = new ExperienceData() };

            ExperienceManifest own = _library.MakeOwn(new LibraryEntry(LibrarySource.Start, "start-room", given), package, "Castle").manifest;

            Assert.AreEqual("Castle", own.name);
            Assert.AreEqual("me", own.authorId);
            Assert.AreNotEqual(given.id, own.id);
            Assert.IsNull(own.remixOf);
            Assert.IsEmpty(own.description);
            Assert.AreEqual(1, own.behaviours["spin"]);
            Assert.AreEqual("Four walls", given.description);
        }

        [Test]
        public void SavingAgainStaysInTheSameFile()
        {
            string path = _library.SaveNew(Package("Roof", "me"));
            ExperiencePackage changed = Package("Roof", "me");
            changed.data.spawn.facing = 90f;

            ExperienceLibrary.WriteOver(path, changed);

            CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(_library.Folder));
            Assert.AreEqual(90f, ReadFile(path).data.spawn.facing);
        }

        [Test]
        public void SavingBringsBackAFileThatWasMovedAway()
        {
            string path = _library.SaveNew(Package("Roof", "me"));
            File.Delete(path);

            ExperienceLibrary.WriteOver(path, Package("Roof", "me"));

            Assert.IsTrue(File.Exists(path));
        }

        [TestCase("Tower", "Tower.vrb")]
        [TestCase("ROOF", "Roof.vrb")]
        public void RenamedFileIsCalledLikeTheExperience(string name, string file)
        {
            string path = _library.SaveNew(Package("Roof", "someone-else"));

            string renamed = _library.RenameFile(path, name);

            Assert.AreEqual(file, Path.GetFileName(renamed));
            CollectionAssert.AreEqual(new[] { renamed }, Directory.GetFiles(_library.Folder));
            ExperiencePackage package = ReadFile(renamed);
            Assert.AreEqual(name, package.manifest.name);
            Assert.AreEqual(name, package.data.name);
            Assert.AreEqual("someone-else", package.manifest.authorId, "Renaming does not make it the player's own.");
        }

        [Test]
        public void RenamingNeverOverwritesAnother()
        {
            string other = _library.SaveNew(Package("Tower", "me"));

            string renamed = _library.RenameFile(_library.SaveNew(Package("Roof", "me")), "Tower");

            Assert.AreNotEqual(other, renamed);
            Assert.AreEqual(2, _library.ScanFolder().Count);
        }

        static ExperiencePackage ReadFile(string path)
        {
            using FileStream stream = File.OpenRead(path);
            return VrbFile.Read(stream);
        }

        [Test]
        public void PersonalTemplatesTravelInsideTheFile()
        {
            var personal = new Dictionary<string, JObject>
            {
                ["my-lamp"] = JObject.Parse(@"{ ""template"": ""my-post"", ""name"": ""My lamp"" }"),
                ["my-post"] = JObject.Parse(@"{ ""shape"": ""Cube"" }"),
                ["unused"] = JObject.Parse(@"{ ""shape"": ""Sphere"" }"),
            };
            var data = new ExperienceData { name = "Street" };
            data.objects["lamp"] = new JObject { ["template"] = "my-lamp" };

            ExperienceData packed = TemplateUsage.Include(personal, data, new TemplateResolver(data.templates, personal));

            CollectionAssert.AreEquivalent(new[] { "my-lamp", "my-post" }, packed.templates.Keys);
            Assert.AreEqual("My lamp", new TemplateResolver(packed.templates).Resolve(packed.objects["lamp"]).name);
            Assert.IsEmpty(data.templates);
            data.objects.Clear();
            Assert.AreEqual(1, packed.objects.Count, "Edits made while saving must not reach the file.");
        }

        [TestCase("Roof", ExpectedResult = "Roof")]
        [TestCase("a/b\\c:d*?", ExpectedResult = "a_b_c_d__")]
        [TestCase("../../evil", ExpectedResult = "_.._evil")]
        [TestCase("...", ExpectedResult = "Experience")]
        [TestCase("", ExpectedResult = "Experience")]
        [TestCase("con", ExpectedResult = "_con")]
        [TestCase("COM1.x", ExpectedResult = "_COM1.x")]
        [TestCase("Çatı", ExpectedResult = "Çatı")]
        public string FileNamesAreSafe(string name) => ExperienceLibrary.FileNameFor(name);

        [Test]
        public void UnknownOrNewerBehavioursAreNoticed()
        {
            var manifest = new ExperienceManifest();
            manifest.behaviours["grabbable"] = 1;
            Assert.IsFalse(ExperienceLibrary.UsesUnknownBehaviours(manifest));
            manifest.behaviours["grabbable"] = 99;
            Assert.IsTrue(ExperienceLibrary.UsesUnknownBehaviours(manifest));
            manifest.behaviours.Clear();
            manifest.behaviours["future"] = 1;
            Assert.IsTrue(ExperienceLibrary.UsesUnknownBehaviours(manifest));
        }

        [Test]
        public void EveryBehaviourInUseIsListed()
        {
            var platform = ExperienceJson.ParseFile<TemplateLibrary>(ReadBuiltIn(ContentFiles.PlatformTemplates));
            var data = new ExperienceData();
            data.objects["light"] = new JObject { ["template"] = "flashlight" };
            data.objects["x"] = JObject.Parse(@"{ ""behaviours"": { ""a"": { ""type"": ""future"", ""version"": 3 } } }");

            Dictionary<string, int> used = TemplateUsage.CollectBehaviours(data, new TemplateResolver(platform.templates));

            CollectionAssert.IsSubsetOf(new[] { "grabbable", "usable", "consumer", "socket", "resource", "light" }, used.Keys);
            Assert.AreEqual(3, used["future"]);
        }

        [Test]
        public void ProfileKeepsItsId()
        {
            string id = PlayerProfile.Load(_root).id;

            Assert.IsNotEmpty(id);
            Assert.AreEqual(id, PlayerProfile.Load(_root).id);
        }

        [Test]
        public void ProfileKeepsTheBodyAndTheVolume()
        {
            PlayerProfile profile = PlayerProfile.Load(_root);
            Assert.AreEqual(BodyKind.FullBody, profile.body.kind);
            profile.body.kind = BodyKind.Armless;
            profile.body.shirt = Color.red;
            profile.volume = 0.3f;
            profile.Save();

            PlayerProfile loaded = PlayerProfile.Load(_root);
            Assert.AreEqual(profile.id, loaded.id);
            Assert.AreEqual(BodyKind.Armless, loaded.body.kind);
            Assert.AreEqual(Color.red, loaded.body.shirt);
            Assert.AreEqual(0.3f, loaded.volume);
            Assert.AreEqual(new BodyLook().trousers, loaded.body.trousers);
        }

        [Test]
        public void ProfileKeepsTheRoom()
        {
            PlayerProfile profile = PlayerProfile.Load(_root);
            Assert.IsNull(profile.room.seat);
            profile.room.table = new RealTable { front = new Vector3(0.1f, 0.74f, 0.5f), turn = 30f, width = 1.2f, depth = 0.6f };
            profile.room.things.Add(new RealThing { kind = RealThingKind.Wall, position = new Vector3(0f, 1f, 2f), rotation = new Vector3(0f, 40f, 0f), size = new Vector3(3f, 2f, 0.1f) });
            profile.room.showsThingsOnlyNear = true;
            profile.room.opacity = 0.5f;
            profile.room.contact = RealThingsContact.Everything;
            profile.Save();

            RealRoom loaded = PlayerProfile.Load(_root).room;
            Assert.IsNull(loaded.seat);
            Assert.AreEqual(profile.room.table.front, loaded.table.front);
            Assert.AreEqual(1.2f, loaded.table.width);
            Assert.AreEqual(1, loaded.things.Count);
            Assert.AreEqual(RealThingKind.Wall, loaded.things[0].kind);
            Assert.AreEqual(profile.room.things[0].rotation, loaded.things[0].rotation);
            Assert.AreEqual(profile.room.things[0].size, loaded.things[0].size);
            Assert.IsTrue(loaded.showsThingsOnlyNear);
            Assert.AreEqual(0.5f, loaded.opacity);
            Assert.AreEqual(RealThingsContact.Everything, loaded.contact);
        }

        [Test]
        public void OlderProfileHasNoOtherThings()
        {
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "profile.json"), "{ \"id\": \"abc\", \"room\": { \"table\": { \"width\": 1.2 } } }");

            RealRoom loaded = PlayerProfile.Load(_root).room;
            Assert.AreEqual(1.2f, loaded.table.width);
            Assert.IsEmpty(loaded.things);
            Assert.AreEqual(1f, loaded.opacity);
            Assert.AreEqual(RealThingsContact.WhatIPutDown, loaded.contact);
        }

        [Test]
        public void OlderProfileGetsTheUsualBodyAndVolume()
        {
            Directory.CreateDirectory(_root);
            File.WriteAllText(Path.Combine(_root, "profile.json"), "{ \"id\": \"abc\", \"name\": \"Somebody\" }");

            PlayerProfile loaded = PlayerProfile.Load(_root);
            Assert.AreEqual("abc", loaded.id);
            Assert.AreEqual(BodyKind.FullBody, loaded.body.kind);
            Assert.AreEqual(1f, loaded.volume);
            Assert.IsNotNull(loaded.room);
        }
    }
}
