using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Core;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Tests.Authoring
{
    public class SettingsSchemaTests
    {
        public enum Mode { First, Second, Third }

        [Serializable]
        public class Nested
        {
            public bool flag = true;
            [UnityEngine.Range(0f, 1f)] public float amount = 0.5f;
        }

        [Serializable]
        public class Sample
        {
            public Nested nested = new Nested();
            public Mode mode = Mode.Third;
            public int count = 3;
            public string text = "x";
            [Word(WordKind.Resource)] public string kind = "ammo";
            [TemplateId] public string template = "";
            public string[] tags = { "a", "b" };
            [ColorUsage(false)] public Color color = Color.red;
            [Tooltip("In metres.")] [Step(0.05f)] public Vector3 size = new Vector3(1f, 2f, 3f);
            [Min(0.001f)] public float weight = 1f;
            public Texture ignoredTexture;
            [NonSerialized] public bool ignoredNonSerialized;
            [HideInInspector] public bool ignoredHidden;
            [SerializeField] bool _privateFlag = false;
            bool _ignoredPrivate = false;

            public bool PrivateFlag => _privateFlag;
            public bool IgnoredPrivate => _ignoredPrivate;
        }

        [Serializable]
        public class Turned
        {
            [AxisNames("Height", "Way")] public Vector3 turn = new Vector3(50f, 330f, 0f);
        }

        [Test]
        public void NumbersOfAVectorCanHaveNames()
        {
            IReadOnlyList<SettingField> fields = SettingsSchema.Pick(typeof(Turned), nameof(Turned.turn));

            Assert.AreEqual(2, fields.Count, "one without a name is not offered");
            Assert.AreEqual("Height", fields[0].Label);
            Assert.AreEqual("Way", fields[1].Label);
            var turned = new Turned();
            fields[1].SetValue(turned, 45f);
            Assert.AreEqual(new Vector3(50f, 45f, 0f), turned.turn);
        }

        static SettingField Find(IReadOnlyList<SettingSection> sections, string name)
        {
            foreach (SettingSection section in sections)
            foreach (SettingField field in section.Fields)
                if (field.Name == name)
                    return field;
            return null;
        }

        static int CountFields(IReadOnlyList<SettingSection> sections)
        {
            int count = 0;
            foreach (SettingSection section in sections)
                count += section.Fields.Count;
            return count;
        }

        [Test]
        public void ExperienceSettingsExposeEverySupportedField()
        {
            IReadOnlyList<SettingSection> sections = SettingsSchema.Build(typeof(ExperienceSettings));

            Assert.AreEqual("Player", sections[0].Title);
            Assert.AreEqual("View", sections[1].Title);
            Assert.AreEqual("Experience Settings", sections[2].Title);
            Assert.AreEqual(typeof(PlayerSettings).GetFields().Length - 1, sections[0].Fields.Count);
            Assert.AreEqual(typeof(ExperienceSettings).GetFields().Length - 1, sections[2].Fields.Count);
            Assert.AreEqual(SettingKind.Choice, Find(sections, "handMode").Kind);
            Assert.AreEqual("One Hand Lift Kg", Find(sections, "oneHandLiftKg").Label);
        }

        [Test]
        public void NewFieldsAppearAndUnsupportedOnesAreSkipped()
        {
            IReadOnlyList<SettingSection> sections = SettingsSchema.Build(typeof(Sample));

            Assert.AreEqual(2, sections.Count);
            Assert.AreEqual("Nested", sections[0].Title);
            Assert.AreEqual(14, CountFields(sections));
            Assert.IsNotNull(Find(sections, "_privateFlag"));
            Assert.IsNull(Find(sections, "ignoredTexture"));
            Assert.IsNull(Find(sections, "ignoredNonSerialized"));
            Assert.IsNull(Find(sections, "ignoredHidden"));
            Assert.IsNull(Find(sections, "_ignoredPrivate"));
        }

        [Test]
        public void ToggleFlipsBool()
        {
            var settings = new ExperienceSettings();
            SettingField field = Find(SettingsSchema.Build(typeof(ExperienceSettings)), "fly");

            field.Change(settings, 1);

            Assert.IsTrue(settings.player.fly);
            Assert.AreEqual("On", field.Format(settings));
        }

        [Test]
        public void ChoiceCyclesAndWraps()
        {
            var sample = new Sample();
            SettingField field = Find(SettingsSchema.Build(typeof(Sample)), "mode");

            field.Change(sample, 1);
            Assert.AreEqual(Mode.First, sample.mode);
            field.Change(sample, -1);
            Assert.AreEqual(Mode.Third, sample.mode);
        }

        [Test]
        public void NumberStepsWithinRange()
        {
            var settings = new ExperienceSettings();
            SettingField field = Find(SettingsSchema.Build(typeof(ExperienceSettings)), "moveSpeed");

            Assert.IsTrue(field.HasRange);
            field.Change(settings, 1);
            Assert.AreEqual(2f + field.Step, settings.player.moveSpeed, 0.0001f);

            for (int i = 0; i < 100; i++)
                field.Change(settings, 1);
            Assert.AreEqual(5f, settings.player.moveSpeed, 0.0001f);

            for (int i = 0; i < 100; i++)
                field.Change(settings, -1);
            Assert.AreEqual(0.5f, settings.player.moveSpeed, 0.0001f);
        }

        [Test]
        public void IntegerWithoutRangeStepsByWholeNumbers()
        {
            var sample = new Sample();
            SettingField field = Find(SettingsSchema.Build(typeof(Sample)), "count");

            field.Change(sample, 1);

            Assert.IsTrue(field.IsInteger);
            Assert.IsFalse(field.HasRange);
            Assert.AreEqual(4, sample.count);
        }

        [Test]
        public void EveryKindOfValueIsRecognised()
        {
            IReadOnlyList<SettingSection> sections = SettingsSchema.Build(typeof(Sample));

            Assert.AreEqual(SettingKind.Text, Find(sections, "text").Kind);
            Assert.AreEqual(SettingKind.Word, Find(sections, "kind").Kind);
            Assert.AreEqual(WordKind.Resource, Find(sections, "kind").Words);
            Assert.AreEqual(SettingKind.Template, Find(sections, "template").Kind);
            Assert.AreEqual(SettingKind.Tags, Find(sections, "tags").Kind);
            Assert.AreEqual("a, b", Find(sections, "tags").Format(new Sample()));
            Assert.AreEqual("None", Find(sections, "template").Format(new Sample()));
            Assert.AreEqual(SettingKind.Color, Find(sections, "color").Kind);
            Assert.IsFalse(Find(sections, "color").HasAlpha);
        }

        [Test]
        public void EachNumberOfAVectorIsAFieldOfItsOwn()
        {
            IReadOnlyList<SettingField> size = SettingsSchema.Pick(typeof(Sample), "size");
            var sample = new Sample();

            Assert.AreEqual(3, size.Count);
            Assert.AreEqual("Size Y", size[1].Label);
            Assert.AreEqual("In metres.", size[1].Description);
            size[1].Change(sample, 1);
            size[2].SetNumber(sample, 7.5);

            Assert.Less(Vector3.Distance(new Vector3(1f, 2.05f, 7.5f), sample.size), 0.0001f);
        }

        [Test]
        public void StepsFollowTheSizeOfANumberWithoutARange()
        {
            SettingField weight = SettingsSchema.Pick(typeof(Sample), "weight")[0];
            var sample = new Sample { weight = 0.02f };

            weight.Change(sample, 1);
            Assert.AreEqual(0.022f, sample.weight, 0.0001f);
            sample.weight = 200f;
            weight.Change(sample, -1);
            Assert.AreEqual(180f, sample.weight, 0.01f);
            weight.SetNumber(sample, -5);
            Assert.AreEqual(0.001f, sample.weight, 0.00001f);
        }

        [Test]
        public void TurningGoesToTidyNumbersAndPastZero()
        {
            SettingField size = SettingsSchema.Pick(typeof(Sample), "size")[0];
            SettingField weight = SettingsSchema.Pick(typeof(Sample), "weight")[0];
            var sample = new Sample { weight = 8.37f };
            float step = weight.StepNow(sample);

            Assert.AreEqual(1f, step, 1e-5f);
            weight.Turn(sample, 1, true, step);
            Assert.AreEqual(8.4f, sample.weight, 1e-4f);
            weight.Turn(sample, 3, false, step);
            Assert.AreEqual(11f, sample.weight, 1e-4f);
            weight.Turn(sample, -50, false, step);
            Assert.AreEqual(0.001f, sample.weight, 1e-5f);
            // Steps grow with it, but not without end.
            sample.weight = 8f;
            for (int i = 0; i < 100; i++)
                weight.Turn(sample, 1, false, step);
            Assert.Less(sample.weight, 1500f);
            Assert.Greater(sample.weight, 100f);

            sample.size.x = 0.1f;
            for (int i = 0; i < 4; i++)
                size.Turn(sample, -1, false, 0.05f);
            Assert.AreEqual(-0.1f, sample.size.x, 1e-4f);
            Assert.AreEqual(2f, sample.size.y);
        }

        [Test]
        public void TurningAListStopsAtItsEnds()
        {
            SettingField mode = Find(SettingsSchema.Build(typeof(Sample)), "mode");
            var sample = new Sample { mode = Mode.Second };

            mode.Turn(sample, 5, false, 0f);
            Assert.AreEqual(Mode.Third, sample.mode);
            mode.Turn(sample, -1, false, 0f);
            Assert.AreEqual(Mode.Second, sample.mode);
            mode.Turn(sample, -9, false, 0f);
            Assert.AreEqual(Mode.First, sample.mode);

            SettingField shape = SettingsSchema.Pick(typeof(ObjectData), "shape")[0];
            var data = new ObjectData { shape = ObjectShape.Sphere };
            shape.Turn(data, -9, false, 0f);
            Assert.AreEqual(ObjectShape.Cube, data.shape);
        }

        [Test]
        public void EverySettingOfEveryBehaviourCanBeEditedAndExplainsItself()
        {
            foreach (BehaviourDefinition definition in BehaviourCatalog.All)
            {
                Assert.IsNotEmpty(definition.Description, definition.Id);
                foreach (string needed in definition.Needs)
                    Assert.IsTrue(BehaviourCatalog.TryGet(needed, out _), definition.Id);
                foreach (System.Reflection.FieldInfo field in definition.SettingsType.GetFields())
                    Assert.IsNotEmpty(Find(SettingsSchema.Build(definition.SettingsType), field.Name)?.Description, $"{definition.Id}.{field.Name}");
            }
        }

        [Test]
        public void MissingNestedObjectIsCreated()
        {
            var sample = new Sample { nested = null };
            SettingField field = Find(SettingsSchema.Build(typeof(Sample)), "flag");

            field.Change(sample, 1);

            Assert.IsNotNull(sample.nested);
            Assert.IsFalse(sample.nested.flag);
        }
    }
}
