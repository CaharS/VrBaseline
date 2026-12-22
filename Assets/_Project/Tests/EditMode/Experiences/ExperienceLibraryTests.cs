using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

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
    }
}
