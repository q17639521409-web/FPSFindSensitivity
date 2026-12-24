using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class FovMathTests
    {
        // CS2 锚点（spec M1-02）：水平 106.26° @16:9 → 垂直 73.74°，容差 0.01°
        [Test]
        public void HorizontalToVerticalFov_Cs2Anchor()
        {
            Assert.AreEqual(73.74, FovMath.HorizontalToVerticalFov(106.26, 16.0 / 9.0), 0.01);
        }

        // Valorant 锚点（spec M1-02）：水平 103° @16:9 → 垂直 70.53°，容差 0.01°
        [Test]
        public void HorizontalToVerticalFov_ValorantAnchor()
        {
            Assert.AreEqual(70.53, FovMath.HorizontalToVerticalFov(103.0, 16.0 / 9.0), 0.01);
        }

        // 方形宽高比水平/垂直 FOV 相等，浮点误差远小于 1e-9
        [Test]
        public void HorizontalToVerticalFov_SquareAspect()
        {
            Assert.AreEqual(90.0, FovMath.HorizontalToVerticalFov(90.0, 1.0), 1e-9);
        }

        [Test]
        public void HorizontalToVerticalFov_ZeroHFov_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FovMath.HorizontalToVerticalFov(0, 16.0 / 9.0));
        }

        [Test]
        public void HorizontalToVerticalFov_HFov180_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FovMath.HorizontalToVerticalFov(180, 16.0 / 9.0));
        }

        [Test]
        public void HorizontalToVerticalFov_NegativeHFov_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FovMath.HorizontalToVerticalFov(-10, 16.0 / 9.0));
        }

        [Test]
        public void HorizontalToVerticalFov_ZeroAspect_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FovMath.HorizontalToVerticalFov(90, 0));
        }

        [Test]
        public void HorizontalToVerticalFov_NegativeAspect_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FovMath.HorizontalToVerticalFov(90, -1.0));
        }
    }
}