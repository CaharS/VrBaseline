using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Authoring;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Authoring
{
    public class ObjectPropertiesTests
    {
        static readonly Color s_Wood = new Color(0.5f, 0.3f, 0.1f);

        static ObjectData Table() => new ObjectData
        {
            shape = ObjectShape.Cube,
            size = new Vector3(2f, 0.1f, 1f),
            color = s_Wood,
            children =
            {
                ["leg"] = new ObjectData { shape = ObjectShape.Cylinder, color = s_Wood },
                ["lamp"] = new ObjectData { shape = ObjectShape.Sphere, color = Color.white, solid = false },
            },
        };

        static SettingField Field(string path) => SettingsSchema.Pick(typeof(ObjectData), path)[0];

        static List<string> Names(ObjectProperties.Group group, ObjectData data, bool isPart = false, bool several = false) =>
            ObjectProperties.FieldsOf(group, data, isPart, several).Select(field => field.Name).Distinct().ToList();

        [Test]
        public void PaintingTheWholeObjectChangesWhatLooksTheSame()
        {
            ObjectData table = Table();

            ObjectProperties.Write(table, Field("color"), Color.blue, false);
            ObjectProperties.Write(table, Field("solid"), false, false);

            Assert.AreEqual(Color.blue, table.color);
            Assert.AreEqual(Color.blue, table.children["leg"].color);
            Assert.AreEqual(Color.white, table.children["lamp"].color);
            Assert.IsFalse(table.children["leg"].solid);
        }

        [Test]
        public void AnObjectWithoutAShapeOfItsOwnLooksLikeItsFirstPart()
        {
            ObjectData ladder = Table();
            ladder.shape = ObjectShape.None;
            ladder.color = Color.green;

            Assert.AreSame(ladder.children["leg"], ObjectProperties.SourceOf(Field("color"), ladder, false));
            ObjectProperties.Write(ladder, Field("color"), Color.blue, false);

            Assert.AreEqual(Color.blue, ladder.children["leg"].color);
            Assert.AreEqual(Color.green, ladder.color);
        }

        [Test]
        public void AChangeOfAPartStaysThere()
        {
            ObjectData table = Table();

            ObjectProperties.Write(table.FindPart("leg"), Field("color"), Color.blue, true);

            Assert.AreEqual(s_Wood, table.color);
            Assert.AreEqual(Color.blue, table.children["leg"].color);
        }

        [Test]
        public void RoundShapesStayRound()
        {
            var ball = new ObjectData { shape = ObjectShape.Cube, size = new Vector3(2f, 0.1f, 1f) };

            ObjectProperties.Write(ball, Field("shape"), ObjectShape.Sphere, false);
            Assert.AreEqual(Vector3.one * 2f, ball.size);
            ObjectProperties.Write(ball, SettingsSchema.Pick(typeof(ObjectData), "size")[1], 0.5f, false);
            Assert.AreEqual(Vector3.one * 0.5f, ball.size);
        }

        [Test]
        public void OnlyWhatMakesADifferenceIsOffered()
        {
            ObjectData table = Table();
            var area = new ObjectData();

            CollectionAssert.AreEqual(new[] { "name", "color", "material", "solid", "tags" }, Names(ObjectProperties.Group.Look, table));
            CollectionAssert.AreEqual(new[] { "enabled", "shape", "model", "color", "material", "solid" }, Names(ObjectProperties.Group.Look, table.children["leg"], true));
            CollectionAssert.AreEqual(new[] { "color", "material", "solid", "tags" }, Names(ObjectProperties.Group.Look, table, false, true));
            CollectionAssert.AreEqual(new[] { "name", "shape", "model", "tags" }, Names(ObjectProperties.Group.Look, area));
            CollectionAssert.AreEqual(new[] { "position", "rotation" }, Names(ObjectProperties.Group.Place, table));
            CollectionAssert.AreEqual(new[] { "position", "rotation", "size" }, Names(ObjectProperties.Group.Place, table.children["leg"], true));
            CollectionAssert.AreEqual(new[] { "mass", "eco" }, Names(ObjectProperties.Group.Physics, area));
            CollectionAssert.AreEqual(new[] { "bounciness", "friction", "absorbs" }, Names(ObjectProperties.Group.Physics, table.children["leg"], true));
        }
    }
}
