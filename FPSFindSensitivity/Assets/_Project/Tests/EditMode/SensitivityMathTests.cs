using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class SensitivityMathTests
    {
        // CS2 验证锚点（ARCHITECTURE.md）：800 DPI × sens 1.0 × yaw 0.022 → 51.95 cm/360，容差 0.01 cm
        [Test]
        public void CmPer360_Cs2Anchor_Returns51Point95()
        {
            Assert.AreEqual(51.95, SensitivityMath.CmPer360(800, 1.0, 0.022), 0.01);
        }

        // Valorant 验证锚点：800 DPI × sens 0.35 × yaw 0.07 → 46.66 cm/360，容差 0.01 cm
        [Test]
        public void CmPer360_ValorantAnchor_Returns46Point66()
        {
            Assert.AreEqual(46.66, SensitivityMath.CmPer360(800, 0.35, 0.07), 0.01);
        }

        // 往返换算一致性：浮点运算误差远小于 1e-6
        [Test]
        public void SensitivityFromCmPer360_RoundTrip_ReturnsOriginalSensitivity()
        {
            double cm = SensitivityMath.CmPer360(800, 1.0, 0.022);
            Assert.AreEqual(1.0, SensitivityMath.SensitivityFromCmPer360(800, cm, 0.022), 1e-6);
        }

        [Test]
        public void CmPer360_ZeroDpi_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.CmPer360(0, 1.0, 0.022));
        }

        [Test]
        public void CmPer360_NegativeSensitivity_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.CmPer360(800, -1.0, 0.022));
        }

        [Test]
        public void CmPer360_ZeroYaw_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.CmPer360(800, 1.0, 0));
        }

        [Test]
        public void SensitivityFromCmPer360_ZeroDpi_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.SensitivityFromCmPer360(0, 51.95, 0.022));
        }

        [Test]
        public void SensitivityFromCmPer360_NegativeCmPer360_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.SensitivityFromCmPer360(800, -1.0, 0.022));
        }

        [Test]
        public void SensitivityFromCmPer360_ZeroYaw_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.SensitivityFromCmPer360(800, 51.95, 0));
        }

        // CS2 锚点：800 DPI × 51.95 cm/360 → 0.022 deg/count，容差 1e-4（spec M1-01）
        [Test]
        public void DegreesPerCount_Cs2Anchor_Returns0Point022()
        {
            Assert.AreEqual(0.022, SensitivityMath.DegreesPerCount(800, 51.95), 1e-4);
        }

        // Valorant 锚点：800 DPI × 46.66 cm/360 → 0.0245 deg/count，容差 1e-4（spec M1-01）
        [Test]
        public void DegreesPerCount_ValorantAnchor_Returns0Point0245()
        {
            Assert.AreEqual(0.0245, SensitivityMath.DegreesPerCount(800, 46.66), 1e-4);
        }

        // 往返一致性：CmPer360 → DegreesPerCount 应还原 yaw 0.022，浮点误差远小于 1e-9
        [Test]
        public void DegreesPerCount_RoundTrip_MatchesYaw()
        {
            double cm = SensitivityMath.CmPer360(800, 1.0, 0.022);
            Assert.AreEqual(0.022, SensitivityMath.DegreesPerCount(800, cm), 1e-9);
        }

        [Test]
        public void DegreesPerCount_ZeroDpi_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.DegreesPerCount(0, 51.95));
        }

        [Test]
        public void DegreesPerCount_NegativeCmPer360_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SensitivityMath.DegreesPerCount(800, -51.95));
        }
    }
}