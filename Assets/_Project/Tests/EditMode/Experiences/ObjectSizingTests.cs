using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class ObjectSizingTests
    {
        [Test]
        public void EverythingInAnObjectGrowsTogether()
        {
            var data = ExperienceJson.Parse<ObjectData>(@"{
                ""shape"": ""Cube"", ""size"": [1, 2, 3],
                ""children"": {
                    ""slider"": {
                        ""position"": [0, 1, 0], ""shape"": ""Cube"", ""size"": [0.1, 0.1, 0.1],
                        ""behaviours"": { ""mechanism"": { ""settings"": { ""motion"": ""Slide"", ""min"": 0, ""max"": 0.4, ""later"": 7 } } }
                    },
                    ""lever"": { ""behaviours"": { ""mechanism"": { ""settings"": { ""max"": 30 } } } },
                    ""sign"": { ""behaviours"": { ""text"": {} } }
                }
            }");

            ObjectSizing.Scale(data, 2f);

            Assert.AreEqual(new Vector3(2f, 4f, 6f), data.size);
            Assert.AreEqual(new Vector3(0f, 2f, 0f), data.children["slider"].position);
            Assert.AreEqual(0.2f, data.children["slider"].size.x, 1e-5f);
            JObject slider = data.children["slider"].behaviours["mechanism"].settings;
            Assert.AreEqual(0.8f, slider.Value<float>("max"), 1e-5f);
            Assert.AreEqual(7, slider.Value<int>("later"), "Settings this version does not know were lost.");
            Assert.IsNull(slider["breakDistance"], "Settings that did not change must not be written.");
            Assert.AreEqual(30f, data.children["lever"].behaviours["mechanism"].settings.Value<float>("max"), "Angles do not grow.");
            Assert.AreEqual(0.12f, data.children["sign"].behaviours["text"].settings.Value<float>("size"), 1e-5f, "Defaults grow too.");
        }

        [Test]
        public void RoundShapesStayRound()
        {
            Assert.AreEqual(new Vector3(2f, 1f, 1f), ObjectSizing.Stretch(ObjectShape.Cube, Vector3.one, 0, 2f));
            Assert.AreEqual(Vector3.one * 2f, ObjectSizing.Stretch(ObjectShape.Sphere, Vector3.one, 1, 2f));
            Assert.AreEqual(new Vector3(2f, 3f, 2f), ObjectSizing.Stretch(ObjectShape.Capsule, new Vector3(1f, 3f, 1f), 2, 2f));
            Assert.AreEqual(ObjectSizing.Shortest, ObjectSizing.Stretch(ObjectShape.Cube, Vector3.one, 2, -5f).z);
        }

        [Test]
        public void OnlyObjectsWithoutPartsAreSingleShapes()
        {
            Assert.IsTrue(ObjectSizing.IsSingleShape(ExperienceJson.Parse<ObjectData>(@"{ ""shape"": ""Cube"", ""children"": { ""a"": { ""enabled"": false } } }")));
            Assert.IsFalse(ObjectSizing.IsSingleShape(ExperienceJson.Parse<ObjectData>(@"{ ""shape"": ""Cube"", ""children"": { ""a"": {} } }")));
            Assert.IsFalse(ObjectSizing.IsSingleShape(new ObjectData()));
        }
    }
}
