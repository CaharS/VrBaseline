using NUnit.Framework;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Tests.Core
{
    public class ObjectTagsTests
    {
        [Test]
        public void HasMatchesIgnoringCase()
        {
            var go = new GameObject("Tagged");
            try
            {
                var tags = go.AddComponent<ObjectTags>();
                tags.SetTags(new[] { "Battery", "small" });
                Assert.IsTrue(tags.Has("battery"));
                Assert.IsTrue(tags.Has("SMALL"));
                Assert.IsFalse(tags.Has("key"));
                tags.SetTags(null);
                Assert.IsFalse(tags.Has("battery"));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
