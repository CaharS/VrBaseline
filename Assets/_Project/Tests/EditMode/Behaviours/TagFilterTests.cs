using NUnit.Framework;
using UnityEngine;
using VrBaseline.Behaviours.Filters;
using VrBaseline.Core;

namespace VrBaseline.Tests.Behaviours
{
    public class TagFilterTests
    {
        GameObject _object;
        ObjectTags _tags;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Tagged");
            _tags = _object.AddComponent<ObjectTags>();
            _tags.SetTags(new[] { "Ball" });
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_object);

        [Test]
        public void MatchingTagIgnoresCase()
        {
            Assert.IsTrue(new TagFilter("ball").Matches(_tags));
            Assert.IsTrue(new TagFilter("arrow", "BALL").Matches(_tags));
            Assert.IsFalse(new TagFilter("arrow").Matches(_tags));
        }

        [Test]
        public void AllMatchesEverythingIncludingUntagged()
        {
            Assert.IsTrue(new TagFilter().Matches(_tags));
            Assert.IsTrue(new TagFilter("arrow", "All").Matches(_tags));
            Assert.IsTrue(new TagFilter(TagFilter.AnyTag).Matches(null));
        }

        [Test]
        public void EmptyOrMissingListMatchesNothing()
        {
            Assert.IsFalse(new TagFilter(new string[0]).Matches(_tags));
            Assert.IsFalse(new TagFilter { tags = null }.Matches(_tags));
            Assert.IsFalse(new TagFilter("ball").Matches(null));
        }

        [Test]
        public void TogglingATagKeepsTheListMeaningful()
        {
            CollectionAssert.AreEqual(new[] { "ball" }, TagFilter.Toggle(new[] { "all" }, "ball"));
            CollectionAssert.AreEqual(new[] { "ball", "fruit" }, TagFilter.Toggle(new[] { "ball" }, "fruit"));
            CollectionAssert.AreEqual(new[] { "fruit" }, TagFilter.Toggle(new[] { "Ball", "fruit" }, "ball"));
            CollectionAssert.AreEqual(new[] { "all" }, TagFilter.Toggle(new[] { "ball", "fruit" }, "all"));
            CollectionAssert.IsEmpty(TagFilter.Toggle(new[] { "all" }, "all"));
        }
    }
}
