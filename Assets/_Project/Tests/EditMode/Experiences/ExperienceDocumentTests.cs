using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class ExperienceDocumentTests
    {
        const string Experience = @"{
            ""templates"": {
                ""ball"": { ""name"": ""Ball"", ""shape"": ""Sphere"", ""size"": [0.2, 0.2, 0.2] },
                ""post"": { ""shape"": ""Cube"", ""children"": { ""top"": { ""shape"": ""Sphere"" } } }
            },
            ""objects"": {
                ""ball"": { ""template"": ""ball"", ""position"": [1.0, 2.0, 3.0] },
                ""post"": { ""template"": ""post"" },
                ""lost"": { ""template"": ""missing"" }
            },
            ""links"": {
                ""hit"": { ""from"": ""ball:grabbable.grabbed"", ""to"": ""post/top:light.play"", ""scale"": 2.0 }
            }
        }";

        ExperienceDocument _document;
        List<EditChange> _heard;

        [SetUp]
        public void SetUp()
        {
            _heard = new List<EditChange>();
            _document = Open(ExperienceJson.ParseFile<ExperienceData>(Experience));
            _document.Changed += changes => _heard.AddRange(changes);
        }

        static ExperienceDocument Open(ExperienceData data) => new ExperienceDocument(data, new TemplateResolver(data.templates));

        JObject State() => ExperienceJson.From(_document.Data);

        static void AreSame(JObject expected, JObject actual) =>
            Assert.IsTrue(JToken.DeepEquals(expected, actual), $"Expected {expected}\nbut was {actual}");

        static IEnumerable<TestCaseData> Edits()
        {
            TestCaseData Case(string name, Action<ExperienceDocument> edit) => new TestCaseData(edit).SetName("{m}(" + name + ")");

            yield return Case("AddFromTemplate", d => d.AddFromTemplate("ball", Vector3.up, new Vector3(0f, 90f, 0f)));
            yield return Case("AddShape", d => d.Add(new ObjectData { shape = ObjectShape.Cube }));
            yield return Case("Move", d => d.Change("ball", "Move", o => o.position = Vector3.zero));
            yield return Case("ChangePart", d => d.Change("post", "Paint", o => o.children["top"].color = Color.red));
            yield return Case("RemoveTemplatePart", d => d.Change("post", "Remove", o => o.children.Remove("top")));
            yield return Case("Delete", d => d.Delete(new[] { "ball" }));
            yield return Case("DeleteSeveral", d => d.Delete(new[] { "ball", "post" }));
            yield return Case("DeleteUnreadable", d => d.Delete(new[] { "lost" }));
            yield return Case("Duplicate", d => d.Duplicate(new[] { "ball", "post" }, Vector3.right));
            yield return Case("DuplicatePart", d => d.DuplicateParts(new[] { "post/top" }, Vector3.right));
            yield return Case("DeletePart", d => d.DeleteParts(new[] { "post/top" }));
            yield return Case("AddPart", d => d.AddPart("post", new ObjectData { shape = ObjectShape.Cube }));
            yield return Case("ChangeByPath", d => d.Change("post/top", "Paint", o => o.color = Color.red));
            yield return Case("Join", d => d.Join(new[] { "ball", "post" }));
            yield return Case("Split", d => d.Split("post"));
            yield return Case("Settings", d => d.ChangeSettings("Fly", s => s.player.fly = !s.player.fly));
            yield return Case("AddFarBelow", d => d.AddFromTemplate("ball", new Vector3(0f, -60f, 0f), Vector3.zero));
            yield return Case("Spawn", d => d.ChangeSpawn("Start", s => s.facing = 45f));
            yield return Case("MoveStart", d => d.ChangeSpawn("Start", s => s.MoveTo(new Vector3(1f, 2f, 3f), 90f)));
            yield return Case("Place", d => d.Place("Fall", new Dictionary<string, Pose>
            {
                { "ball", new Pose(Vector3.down, Quaternion.Euler(10f, 20f, 30f)) },
                { "post", new Pose(Vector3.left, Quaternion.identity) },
            }));
            yield return Case("Environment", d => d.ChangeEnvironment("Fog", e => e.fog = true));
            yield return Case("Group", d =>
            {
                using (d.Group("Several"))
                {
                    string id = d.AddFromTemplate("ball", Vector3.up, Vector3.zero);
                    d.Change(id, "Move", o => o.position = Vector3.left);
                    d.Delete(new[] { "post" });
                    d.ChangeSpawn("Start", s => s.position = Vector3.back);
                }
            });
        }

        [TestCaseSource(nameof(Edits))]
        public void EveryEditIsOneStepBackAndForth(Action<ExperienceDocument> edit)
        {
            JObject before = State();
            edit(_document);
            JObject after = State();
            Assert.IsFalse(JToken.DeepEquals(before, after));
            Assert.IsNotEmpty(_heard);

            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(_document.Undo());
                AreSame(before, State());
                Assert.IsNull(_document.UndoLabel);
                Assert.IsTrue(_document.Redo());
                AreSame(after, State());
                Assert.IsNull(_document.RedoLabel);
            }
        }

        [TestCaseSource(nameof(Edits))]
        public void EditedExperienceSurvivesTheFile(Action<ExperienceDocument> edit)
        {
            edit(_document);
            AreSame(State(), ExperienceJson.From(ExperienceJson.ParseFile<ExperienceData>(ExperienceJson.Write(_document.Data))));
        }

        [Test]
        public void EditsAreStoredAsDifferencesFromTheTemplate()
        {
            string id = _document.AddFromTemplate("ball", new Vector3(1.00001f, 0f, 0f), Vector3.zero);

            AreSame(JObject.Parse(@"{ ""template"": ""ball"", ""position"": [1.0, 0.0, 0.0] }"), _document.Data.objects[id]);
        }

        [Test]
        public void DeletingAnObjectTakesItsLinksAlong()
        {
            _document.Delete(new[] { "post" });

            Assert.IsFalse(_document.Data.links.ContainsKey("hit"));
            Assert.IsTrue(_document.Data.objects.ContainsKey("ball"));
        }

        [Test]
        public void CopiesAreLinkedToEachOther()
        {
            IReadOnlyList<string> copies = _document.Duplicate(new[] { "ball", "post" }, Vector3.right);

            CollectionAssert.AreEqual(new[] { "ball-2", "post-2" }, copies);
            Assert.AreEqual(new Vector3(2f, 2f, 3f), _document.Read("ball-2").position);
            LinkData link = _document.Data.links["hit-2"];
            Assert.AreEqual("ball-2:grabbable.grabbed", link.from);
            Assert.AreEqual("post-2/top:light.play", link.to);
            Assert.AreEqual(2f, link.scale);
        }

        [Test]
        public void CopyOfOneEndLeavesTheLinkAlone()
        {
            _document.Duplicate(new[] { "ball" }, Vector3.zero);

            Assert.AreEqual(1, _document.Data.links.Count);
        }

        [Test]
        public void NewIdsAreFreeAndUsableInLinks()
        {
            Assert.AreEqual("ball-2", _document.AddFromTemplate("ball", Vector3.zero, Vector3.zero));
            Assert.AreEqual("ball-3", _document.Duplicate(new[] { "ball-2" }, Vector3.zero)[0]);
            Assert.AreEqual("my-sign-1", _document.Add(new ObjectData { name = " My / Sign: 1. " }));
            Assert.AreEqual("object", _document.Add(new ObjectData { name = "图" }));
        }

        [Test]
        public void ChangingNothingIsNoStep()
        {
            _document.Change("ball", "Move", o => o.position = new Vector3(1f, 2f, 3f));
            _document.ChangeSpawn("Start", s => { });
            using (_document.Group("Back and forth"))
            {
                _document.Change("ball", "Move", o => o.position = Vector3.zero);
                _document.Change("ball", "Move", o => o.position = new Vector3(1f, 2f, 3f));
            }

            Assert.IsNull(_document.UndoLabel);
        }

        [Test]
        public void OnlyWhatWasMovedIsRounded()
        {
            _document.Change("ball", "Move", o => o.rotation = new Vector3(0f, 12.3456f, 0f));
            Assert.AreEqual(12.35f, _document.Read("ball").rotation.y);

            _document.Data.objects["post"] = JObject.Parse(@"{ ""template"": ""post"", ""rotation"": [0, 12.3456, 0] }");
            _document.Change("post", "Paint", o => o.color = Color.red);
            Assert.AreEqual(12.3456f, _document.Read("post").rotation.y);
        }

        [Test]
        public void FilesWrittenByHandLeaveNoEmptySteps()
        {
            _document.Data.objects["ball"] = JObject.Parse(@"{ ""template"": ""ball"", ""name"": ""Ball"", ""position"": [1, 2, 3] }");
            using (_document.Group("Back and forth"))
            {
                _document.Change("ball", "Move", o => o.position = Vector3.zero);
                _document.Change("ball", "Move", o => o.position = new Vector3(1f, 2f, 3f));
            }

            Assert.IsNull(_document.UndoLabel);
        }

        [Test]
        public void NewEditEndsRedo()
        {
            _document.Change("ball", "Move", o => o.position = Vector3.zero);
            _document.Undo();
            Assert.AreEqual("Move", _document.RedoLabel);

            _document.ChangeSpawn("Start", s => s.facing = 10f);

            Assert.IsFalse(_document.Redo());
            Assert.AreEqual("Start", _document.UndoLabel);
        }

        [Test]
        public void GroupsInsideGroupsAreOneStep()
        {
            using (_document.Group("Outer"))
            {
                using (_document.Group("Inner"))
                    _document.ChangeSpawn("Start", s => s.facing = 10f);
                Assert.IsFalse(_document.Undo());
                _document.ChangeSpawn("Start", s => s.facing = 20f);
            }

            Assert.AreEqual("Outer", _document.UndoLabel);
            _document.Undo();
            Assert.AreEqual(0f, _document.Data.spawn.facing);
            Assert.IsNull(_document.UndoLabel);
        }

        [Test]
        public void WhatFollowsIsUndoneWithTheLastStep()
        {
            JObject before = State();
            _document.Change("ball", "Move", o => o.position = Vector3.up);
            using (_document.GroupWithLast("Fall"))
                _document.Place("Fall", new Dictionary<string, Pose> { { "ball", new Pose(Vector3.zero, Quaternion.identity) }, { "post", new Pose(Vector3.left, Quaternion.identity) } });

            Assert.AreEqual("Move", _document.UndoLabel);
            JObject after = State();
            _document.Undo();
            AreSame(before, State());
            Assert.IsNull(_document.UndoLabel);
            _document.Redo();
            AreSame(after, State());
        }

        [Test]
        public void WithoutALastStepItIsOneOfItsOwn()
        {
            using (_document.GroupWithLast("Fall"))
                _document.Place("Fall", new Dictionary<string, Pose> { { "ball", new Pose(Vector3.zero, Quaternion.identity) } });

            Assert.AreEqual("Fall", _document.UndoLabel);
        }

        [Test]
        public void PlacingKeepsTheAnglesOfWhatIsNotTurned()
        {
            _document.Change("ball", "Turn", o => o.rotation = new Vector3(0f, 0f, 270f));
            _document.Place("Move", new Dictionary<string, Pose> { { "ball", new Pose(Vector3.up, Quaternion.Euler(0f, 0f, -90f)) } });

            Assert.AreEqual(new Vector3(0f, 0f, 270f), _document.Read("ball").rotation);
            Assert.AreEqual(Vector3.up, _document.Read("ball").position);
        }

        [Test]
        public void DeepStartIsNotTakenForAFall()
        {
            _document.ChangeSpawn("Start", s => s.MoveTo(new Vector3(0f, -30f, 0f), 0f));

            Assert.Less(_document.Data.spawn.resetHeight, -31f);
        }

        [Test]
        public void WhatIsBuiltFarBelowCanBeFallenOnto()
        {
            float before = _document.Data.spawn.resetHeight;
            _document.AddFromTemplate("ball", new Vector3(0f, -3f, 0f), Vector3.zero);
            Assert.AreEqual(before, _document.Data.spawn.resetHeight);

            string street = _document.AddFromTemplate("ball", new Vector3(0f, -60f, 0f), Vector3.zero);
            Assert.Less(_document.Data.spawn.resetHeight, -60f);
            _document.Change(street, "Move", o => o.position.y = -90f);
            Assert.Less(_document.Data.spawn.resetHeight, -90f);

            _document.Undo();
            _document.Undo();
            Assert.AreEqual(before, _document.Data.spawn.resetHeight);
        }

        [Test]
        public void KnowsWhetherItIsSaved()
        {
            Assert.IsFalse(_document.HasUnsavedChanges);
            _document.Change("ball", "Move", o => o.position = Vector3.zero);
            Assert.IsTrue(_document.HasUnsavedChanges);
            _document.MarkSaved(_document.Revision);
            Assert.IsFalse(_document.HasUnsavedChanges);

            _document.Undo();
            Assert.IsTrue(_document.HasUnsavedChanges, "The file still has what was undone.");
            _document.Redo();
            Assert.IsFalse(_document.HasUnsavedChanges);

            _document.Undo();
            _document.Change("ball", "Move", o => o.position = Vector3.one);
            Assert.IsTrue(_document.HasUnsavedChanges, "Another step in the place of the saved one.");
        }

        [Test]
        public void WhatIsAddedToTheSavedStepIsUnsaved()
        {
            _document.Change("ball", "Move", o => o.position = Vector3.zero);
            _document.MarkSaved(_document.Revision);

            using (_document.GroupWithLast("Fall"))
                _document.Change("ball", "Fall", o => o.position = Vector3.down);

            Assert.IsTrue(_document.HasUnsavedChanges);
        }

        [Test]
        public void EditsMadeWhileSavingStayUnsaved()
        {
            _document.Change("ball", "Move", o => o.position = Vector3.zero);
            int written = _document.Revision;
            _document.Change("ball", "Move", o => o.position = Vector3.one);

            _document.MarkSaved(written);

            Assert.IsTrue(_document.HasUnsavedChanges);
            _document.Undo();
            Assert.IsFalse(_document.HasUnsavedChanges);
        }

        [Test]
        public void UndoingEverythingAfterForgettingStepsIsStillUnsaved()
        {
            for (int i = 0; i <= ExperienceDocument.MaxSteps; i++)
                _document.ChangeSpawn("Turn", s => s.facing += 1f);
            while (_document.Undo())
            {
            }

            Assert.IsTrue(_document.HasUnsavedChanges);
        }

        [Test]
        public void SeveralObjectsChangeInOneStep()
        {
            JObject before = State();

            _document.Change(new[] { "ball", "post" }, "Lift", (id, o) => o.position += Vector3.up);

            Assert.AreEqual(2, _heard.Count);
            Assert.AreEqual(3f, _document.Read("ball").position.y);
            Assert.AreEqual(1f, _document.Read("post").position.y);
            _document.Undo();
            AreSame(before, State());
        }

        [Test]
        public void OldestStepsAreForgotten()
        {
            for (int i = 1; i <= ExperienceDocument.MaxSteps + 5; i++)
                _document.ChangeSpawn("Start", s => s.facing = i);

            int undone = 0;
            while (_document.Undo())
                undone++;
            Assert.AreEqual(ExperienceDocument.MaxSteps, undone);
            Assert.AreEqual(5f, _document.Data.spawn.facing);
        }

        [Test]
        public void FullExperienceRefusesMoreObjects()
        {
            var data = new ExperienceData();
            for (int i = 0; i < VrbFile.MaxObjects; i++)
                data.objects.Add("o" + i, new JObject());
            ExperienceDocument document = Open(data);

            Assert.Throws<InvalidOperationException>(() => document.Add(new ObjectData()));
            Assert.AreEqual(VrbFile.MaxObjects, data.objects.Count);
        }

        // Moving something and undoing it must not lose or change anything a built-in object is made of.
        [TestCase("plank-walk")]
        [TestCase("head-ball")]
        [TestCase("physics-room")]
        [TestCase("museum")]
        public void BuiltInObjectsSurviveEditing(string file)
        {
            string Read(string path) => File.ReadAllText(Path.Combine(Application.streamingAssetsPath, path));
            var platform = ExperienceJson.ParseFile<TemplateLibrary>(Read(ContentFiles.PlatformTemplates));
            var data = ExperienceJson.ParseFile<ExperienceData>(Read(ContentFiles.ExperienceFile(file)));
            var document = new ExperienceDocument(data, new TemplateResolver(data.templates, platform.templates));

            foreach (string id in new List<string>(data.objects.Keys))
            {
                ObjectData before = document.Read(id);
                string expected = ExperienceJson.Write(before);
                document.Change(id, "Move", o => o.position += Vector3.up);
                ObjectData moved = document.Read(id);
                moved.position = before.position;
                Assert.AreEqual(expected, ExperienceJson.Write(moved), id);
                document.Undo();
                Assert.AreEqual(expected, ExperienceJson.Write(document.Read(id)), id);
            }
        }
    }
}
