using NUnit.Framework;
using UnityEngine;
using VrBaseline.Core.Lens;

namespace VrBaseline.Tests.Core.Lens
{
    public class HeadsetLensTests
    {
        // An eye sees further to its own side.
        static readonly Matrix4x4 s_LeftEye = Matrix4x4.Frustum(-1.54f, 1.05f, -1.41f, 1.41f, 1f, 100f);

        static Vector2 Seen(Matrix4x4 projection, Vector3 point) => projection.MultiplyPoint(point);

        [TestCase(0.4f)]
        [TestCase(3f)]
        public void EverythingGrowsAroundWhatIsStraightAhead(float zoom)
        {
            Matrix4x4 zoomed = HeadsetLens.Zoomed(s_LeftEye, zoom);
            var ahead = new Vector3(0f, 0f, -5f);
            var aside = new Vector3(0.7f, -0.4f, -5f);

            Assert.Less((Seen(s_LeftEye, ahead) - Seen(zoomed, ahead)).magnitude, 1e-5f, "both eyes still meet there");
            Vector2 usual = Seen(s_LeftEye, aside) - Seen(s_LeftEye, ahead);
            Assert.Less((usual * zoom - (Seen(zoomed, aside) - Seen(zoomed, ahead))).magnitude, 1e-5f);
        }

        // It is not public yet, so another version of the package may have moved it.
        [Test]
        public void TheRenderPipelineStillLetsTheLensIn() => Assert.IsTrue(HeadsetLens.Fits);
    }
}
