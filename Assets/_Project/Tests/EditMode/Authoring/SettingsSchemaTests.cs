using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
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
            public string ignoredText = "x";
            public Vector3 ignoredVector;
            [NonSerialized] public bool ignoredNonSerialized;
            [HideInInspector] public bool ignoredHidden;
            [SerializeField] bool _privateFlag = false;
            bool _ignoredPrivate = false;

            public bool PrivateFlag => _privateFlag;
            public bool IgnoredPrivate => _ignoredPrivate;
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
            Assert.AreEqual("Experience Settings", sections[1].Title);
            Assert.AreEqual(typeof(PlayerSettings).GetFields().Length, sections[0].Fields.Count);
            Assert.AreEqual(typeof(ExperienceSettings).GetFields().Length - 1, sections[1].Fields.Count);
            Assert.AreEqual(SettingKind.Choice, Find(sections, "handMode").Kind);
            Assert.AreEqual("One Hand Lift Kg", Find(sections, "oneHandLiftKg").Label);
        }

        [Test]
        public void NewFieldsAppearAndUnsupportedOnesAreSkipped()
        {
            IReadOnlyList<SettingSection> sections = SettingsSchema.Build(typeof(Sample));

            Assert.AreEqual(2, sections.Count);
            Assert.AreEqual("Nested", sections[0].Title);
            Assert.AreEqual(5, CountFields(sections));
            Assert.IsNotNull(Find(sections, "_privateFlag"));
            Assert.IsNull(Find(sections, "ignoredText"));
            Assert.IsNull(Find(sections, "ignoredVector"));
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
