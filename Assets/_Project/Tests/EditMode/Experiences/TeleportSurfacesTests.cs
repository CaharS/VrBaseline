using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using VrBaseline.Experiences;

namespace VrBaseline.Tests.Experiences
{
    public class TeleportSurfacesTests
    {
        GameObject _root;

        [SetUp]
        public void SetUp() => _root = new GameObject("Root");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void OnlySolidThingsThatStandStillAreSurfaces()
        {
            var palette = UnityEditor.AssetDatabase.LoadAssetAtPath<ObjectPalette>("Assets/_Project/Config/ObjectPalette.asset");
            var resolver = new TemplateResolver(new Dictionary<string, JObject>());
            var builder = new ObjectBuilder(resolver, palette, _root.transform);
            JObject objects = JObject.Parse(@"{
                'floor': { 'shape': 'Cube', 'children': { 'step': { 'shape': 'Cube' } } },
                'ghost': { 'shape': 'Cube', 'solid': false },
                'ball': { 'shape': 'Sphere', 'behaviours': { 'grabbable': {} } },
                'crate': { 'shape': 'Cube', 'behaviours': { 'physical': {} } },
                'ladder': { 'shape': 'Cube', 'behaviours': { 'climbable': {} } },
                'trigger': { 'behaviours': { 'area': {} } } }");
            foreach (JProperty entry in objects.Properties())
                builder.Build(entry.Name, resolver.Resolve((JObject)entry.Value));

            new TeleportSurfaces(_root.transform);

            var area = _root.GetComponentInChildren<TeleportationArea>();
            CollectionAssert.AreEquivalent(new[] { "floor", "step" }, area.colliders.Select(collider => collider.transform.parent.name));
        }
    }
}
