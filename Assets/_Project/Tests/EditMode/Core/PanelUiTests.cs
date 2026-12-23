using NUnit.Framework;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Tests.Core
{
    public class PanelUiTests
    {
        GameObject _hand;

        [SetUp]
        public void SetUp() => _hand = new GameObject("Hand");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_hand);

        // Unity gives up inverting matrices that are too small, and then the words on a panel disappear.
        [TestCase(1f)]
        [TestCase(0.1f)]
        [TestCase(0.05f)]
        public void WordsStayVisibleHoweverSmallThePlayerIs(float playerSize)
        {
            _hand.transform.localScale = Vector3.one * playerSize;
            RectTransform content = PanelUi.CreateCanvas(_hand.transform, new Vector2(400f, 300f), 0.0006f, null);

            Assert.AreNotEqual(0f, content.GetComponentInParent<Canvas>().transform.localToWorldMatrix.inverse.m00);
            Vector3 corner = content.TransformPoint(content.rect.max);
            Assert.AreEqual(200f * 0.0006f * playerSize, corner.x, 1e-6f);
            Assert.AreEqual(150f * 0.0006f * playerSize, corner.y, 1e-6f);
        }
    }
}
