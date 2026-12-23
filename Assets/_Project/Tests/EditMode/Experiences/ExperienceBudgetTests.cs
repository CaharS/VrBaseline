using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class ExperienceBudgetTests
    {
        [Test]
        public void SceneryIsDrawnTogetherAndMovingThingsAlone()
        {
            var root = new GameObject("Root");
            try
            {
                var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
                var resolver = new TemplateResolver(new Dictionary<string, JObject>());
                var builder = new ObjectBuilder(resolver, palette, root.transform, true);
                var built = new Dictionary<string, ExperienceObject>();
                void Add(string id, string json)
                {
                    built.Add(id, builder.Build(id, resolver.Resolve(JObject.Parse(json))));
                    built[id].gameObject.SetActive(true);
                    builder.MakeReachable(built[id]);
                }
                Add("a", "{ 'shape': 'Cube', 'position': [1, 0, 5] }");
                Add("b", "{ 'shape': 'Cube', 'position': [3, 0, 5], 'children': { 'lid': { 'shape': 'Cube' } } }");
                Add("ball", "{ 'shape': 'Sphere', 'position': [2, 0, 5], 'behaviours': { 'grabbable': {} } }");
                Add("behind", "{ 'shape': 'Sphere', 'position': [2, 0, -5], 'behaviours': { 'physical': {} } }");
                Add("wind", "{ 'position': [2, 0, 5], 'behaviours': { 'wind': {} } }");

                var budget = new ExperienceBudget();
                budget.Measure(built);

                Assert.AreEqual(6, budget.Parts);
                Assert.AreEqual(2, budget.Moving);
                // The blocks as one and the ball. What is behind the player is not seen with them.
                Assert.AreEqual(2, budget.CountDrawn(new Vector3(2f, 0f, 0f)));
                Assert.AreEqual(ExperienceBudget.Level.Fine, budget.MovingLevel);
                Assert.AreEqual(ExperienceBudget.Level.Much, ExperienceBudget.DrawnLevel(150));
                Assert.AreEqual(ExperienceBudget.Level.TooMuch, ExperienceBudget.DrawnLevel(201));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
