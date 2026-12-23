using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class WordListTests
    {
        static readonly JObject[] s_Objects =
        {
            JObject.Parse(@"{ 'tags': ['ball', 'Fruit'], 'children': { 'arm': { 'behaviours': { 'socket': { 'settings': { 'acceptTags': ['battery', 'fruit'] } } } } } }"),
            JObject.Parse(@"{ 'behaviours': { 'resource': { 'settings': { 'kind': 'fuel' } }, 'converter': { 'settings': { 'inputTags': ['wood'], 'outputKind': 'heat', 'inputKind': '' } } } }"),
        };

        [Test]
        public void WordsInUseAreFoundOnce()
        {
            CollectionAssert.AreEqual(new[] { "ball", "battery", "Fruit", "wood" }, WordList.Tags(s_Objects));
            CollectionAssert.AreEqual(new[] { "fuel", "heat" }, WordList.Resources(s_Objects));
        }

        [Test]
        public void PartsOfPartsHaveAPath()
        {
            var data = new ObjectData { children = { ["arm"] = new ObjectData { children = { ["handle"] = new ObjectData { name = "Grip" } } } } };

            List<string> parts = WordList.Parts(data);

            CollectionAssert.AreEqual(new[] { "arm", "arm/handle" }, parts);
            Assert.AreEqual("Grip", data.FindPart(parts[1]).name);
            Assert.AreSame(data, data.FindPart(""));
            Assert.IsNull(data.FindPart("leg/handle"));
        }
    }
}
