using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class GameProfilesTests
    {
        // 锚点 1（spec M1-10a 第 3 节）：yaw 常量，double 容差 0.01 远宽于常量精确值，此处用 1e-9 精确断言
        [Test]
        public void GetYaw_Cs2_Returns0Point022()
        {
            Assert.AreEqual(0.022, GameProfiles.GetYaw("cs2"), 1e-9);
        }

        [Test]
        public void GetYaw_Valorant_Returns0Point07()
        {
            Assert.AreEqual(0.07, GameProfiles.GetYaw("valorant"), 1e-9);
        }

        // 锚点 2：大小写/首尾空白鲁棒
        [Test]
        public void IsSupported_MixedCaseAndWhitespace_ReturnsTrue()
        {
            Assert.IsTrue(GameProfiles.IsSupported("CS2"));
            Assert.IsTrue(GameProfiles.IsSupported(" Valorant "));
        }

        // 锚点 2：null/空/不支持 → false
        [Test]
        public void IsSupported_NullEmptyOrUnknown_ReturnsFalse()
        {
            Assert.IsFalse(GameProfiles.IsSupported(null));
            Assert.IsFalse(GameProfiles.IsSupported(""));
            Assert.IsFalse(GameProfiles.IsSupported("   "));
            Assert.IsFalse(GameProfiles.IsSupported("apex"));
        }

        // 锚点 3（ARCHITECTURE.md 第 3 节）：CS2 800 DPI × sens 1.0 → 51.95 cm/360，容差 0.01 cm
        [Test]
        public void ToCmPer360_Cs2Anchor_Returns51Point95()
        {
            Assert.AreEqual(51.95, GameProfiles.ToCmPer360("cs2", 800, 1.0), 0.01);
        }

        // 锚点 4：Valorant 800 DPI × sens 0.35 → 46.66 cm/360，容差 0.01 cm
        [Test]
        public void ToCmPer360_ValorantAnchor_Returns46Point66()
        {
            Assert.AreEqual(46.66, GameProfiles.ToCmPer360("valorant", 800, 0.35), 0.01);
        }

        // 锚点 5：CS2 800 DPI × 51.95 cm/360 → sens ≈ 1.0，容差 0.001
        [Test]
        public void ToGameSensitivity_Cs2Anchor_Returns1Point0()
        {
            Assert.AreEqual(1.0, GameProfiles.ToGameSensitivity("cs2", 800, 51.95), 0.001);
        }

        // 锚点 6：往返一致性（valorant 800 DPI sens 0.5），浮点误差 < 1e-9
        [Test]
        public void ToGameSensitivity_ValorantRoundTrip_ReturnsOriginalSensitivity()
        {
            double cm = GameProfiles.ToCmPer360("valorant", 800, 0.5);
            Assert.AreEqual(0.5, GameProfiles.ToGameSensitivity("valorant", 800, cm), 1e-9);
        }

        // 锚点 7：推荐水平 FOV（ARCHITECTURE.md 3.5），float 容差 1e-3
        [Test]
        public void GetRecommendedHorizontalFov_Cs2_Returns106Point26()
        {
            Assert.AreEqual(106.26f, GameProfiles.GetRecommendedHorizontalFov("cs2"), 1e-3f);
        }

        [Test]
        public void GetRecommendedHorizontalFov_Valorant_Returns103()
        {
            Assert.AreEqual(103f, GameProfiles.GetRecommendedHorizontalFov("valorant"), 1e-3f);
        }

        // 锚点 8：不支持的游戏 → ArgumentException（GetYaw/GetRecommendedHorizontalFov/换算入口）
        [Test]
        public void GetYaw_UnsupportedGame_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => GameProfiles.GetYaw("apex"));
        }

        [Test]
        public void ToCmPer360_UnsupportedGame_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => GameProfiles.ToCmPer360("apex", 800, 1.0));
        }

        // null 游戏 id 同样按不支持处理
        [Test]
        public void GetYaw_NullGame_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => GameProfiles.GetYaw(null));
        }

        // 锚点 9：非法数值由 SensitivityMath 守卫抛 ArgumentOutOfRangeException
        [Test]
        public void ToCmPer360_ZeroDpi_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameProfiles.ToCmPer360("cs2", 0, 1.0));
        }

        [Test]
        public void ToCmPer360_ZeroSensitivity_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameProfiles.ToCmPer360("cs2", 800, 0));
        }

        [Test]
        public void ToGameSensitivity_ZeroCmPer360_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => GameProfiles.ToGameSensitivity("valorant", 800, 0));
        }

        // 大小写鲁棒性同样作用于换算入口
        [Test]
        public void ToCmPer360_MixedCaseGame_ReturnsSameAsLowercase()
        {
            Assert.AreEqual(
                GameProfiles.ToCmPer360("cs2", 800, 1.0),
                GameProfiles.ToCmPer360(" CS2 ", 800, 1.0),
                1e-12);
        }
    }
}