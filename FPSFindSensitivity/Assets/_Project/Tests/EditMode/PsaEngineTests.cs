using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class PsaEngineTests
    {
        // 锚点容差统一 1e-4（spec M1-08a §3），float 断言用 float 重载
        private const float Tol = 1e-4f;

        // 锚点 1：Quick = 3 轮，spread 0.50/0.30/0.15
        [Test]
        public void Quick_Config_MatchesSpec()
        {
            PsaSettings quick = PsaEngine.Quick;
            Assert.AreEqual(3, quick.RoundCount);
            Assert.AreEqual(3, quick.Spreads.Length);
            Assert.AreEqual(0.50f, quick.Spreads[0], Tol);
            Assert.AreEqual(0.30f, quick.Spreads[1], Tol);
            Assert.AreEqual(0.15f, quick.Spreads[2], Tol);
        }

        // 锚点 2：Normal = 7 轮，spread 0.50/0.50/0.40/0.30/0.20/0.10/0.05
        [Test]
        public void Normal_Config_MatchesSpec()
        {
            PsaSettings normal = PsaEngine.Normal;
            Assert.AreEqual(7, normal.RoundCount);
            float[] expected = { 0.50f, 0.50f, 0.40f, 0.30f, 0.20f, 0.10f, 0.05f };
            Assert.AreEqual(expected.Length, normal.Spreads.Length);
            for (int i = 0; i < expected.Length; i++)
                Assert.AreEqual(expected[i], normal.Spreads[i], Tol);
        }

        // 锚点 3：GetCandidates(50, Quick, 0) → 25 / 75
        [Test]
        public void GetCandidates_QuickRound0_Returns25And75()
        {
            PsaEngine.GetCandidates(50f, PsaEngine.Quick, 0, out float low, out float high);
            Assert.AreEqual(25f, low, Tol);
            Assert.AreEqual(75f, high, Tol);
        }

        // 锚点 4：GetCandidates(50, Normal, 6) → 47.5 / 52.5
        [Test]
        public void GetCandidates_NormalRound6_Returns47Point5And52Point5()
        {
            PsaEngine.GetCandidates(50f, PsaEngine.Normal, 6, out float low, out float high);
            Assert.AreEqual(47.5f, low, Tol);
            Assert.AreEqual(52.5f, high, Tol);
        }

        // 锚点 5：NextBase(50, 75) → 62.5
        [Test]
        public void NextBase_50And75_Returns62Point5()
        {
            Assert.AreEqual(62.5f, PsaEngine.NextBase(50f, 75f), Tol);
        }

        // 锚点 6（spec 已修订）：GetFinalInterval(50, Quick) → 46.25 / 53.75（±7.5% = 0.15/2）
        [Test]
        public void GetFinalInterval_Quick50_Returns46Point25And53Point75()
        {
            PsaEngine.GetFinalInterval(50f, PsaEngine.Quick, out float low, out float high);
            Assert.AreEqual(46.25f, low, Tol);
            Assert.AreEqual(53.75f, high, Tol);
        }

        // 锚点 7：GetFinalInterval(50, Normal) → 48.75 / 51.25（±2.5% = 0.05/2）
        [Test]
        public void GetFinalInterval_Normal50_Returns48Point75And51Point25()
        {
            PsaEngine.GetFinalInterval(50f, PsaEngine.Normal, out float low, out float high);
            Assert.AreEqual(48.75f, low, Tol);
            Assert.AreEqual(51.25f, high, Tol);
        }

        // 锚点 8：base=50，Normal 7 轮每轮选 high，逐轮 NextBase。
        // 注意：spec 锚点写的末轮 base≈92.857 与 §2 定死公式矛盾——
        // 按 nextBase=(base+chosen)/2、high=base*(1+spread) 推导，末轮 base=50*∏(1+s/2)=127.6365234375，
        // 92.857 无法由任何选择组合得出（已报告设计师裁决）。此处按公式断言。
        [Test]
        public void FullFlow_NormalAlwaysHigh_ConvergesPerFormula()
        {
            PsaSettings normal = PsaEngine.Normal;
            float baseCm = 50f;
            for (int round = 0; round < normal.RoundCount; round++)
            {
                PsaEngine.GetCandidates(baseCm, normal, round, out _, out float high);
                baseCm = PsaEngine.NextBase(baseCm, high);
            }

            // 50 * 1.25 * 1.25 * 1.2 * 1.15 * 1.1 * 1.05 * 1.025 = 127.6365234375，容差 0.01（spec 锚点 8）
            Assert.AreEqual(127.6365f, baseCm, 0.01f);

            // 末轮区间宽度/base = lastSpread = 0.05（即 ±2.5%），容差 1e-4
            PsaEngine.GetFinalInterval(baseCm, normal, out float low, out float highInterval);
            Assert.AreEqual(0.05f, (highInterval - low) / baseCm, Tol);
        }

        // 锚点 9：Quick 属性每次返回独立实例，修改一次返回的 Spreads 不影响下次返回
        [Test]
        public void Quick_Property_ReturnsIndependentInstances()
        {
            PsaSettings first = PsaEngine.Quick;
            first.Spreads[0] = 0.9f;
            first.RoundCount = 99;

            PsaSettings second = PsaEngine.Quick;
            Assert.AreEqual(3, second.RoundCount);
            Assert.AreEqual(0.50f, second.Spreads[0], Tol);
        }

        // 锚点 9：Normal 属性同样返回独立实例
        [Test]
        public void Normal_Property_ReturnsIndependentInstances()
        {
            PsaSettings first = PsaEngine.Normal;
            first.Spreads[6] = 0.9f;

            PsaSettings second = PsaEngine.Normal;
            Assert.AreEqual(0.05f, second.Spreads[6], Tol);
        }

        // 锚点 10：base=0 → ArgumentOutOfRangeException
        [Test]
        public void GetCandidates_ZeroBase_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => PsaEngine.GetCandidates(0f, PsaEngine.Quick, 0, out _, out _));
        }

        // 锚点 10：roundIndex 越界（负数与 ≥RoundCount）→ ArgumentOutOfRangeException
        [Test]
        public void GetCandidates_RoundIndexOutOfRange_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => PsaEngine.GetCandidates(50f, PsaEngine.Quick, -1, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(
                () => PsaEngine.GetCandidates(50f, PsaEngine.Quick, 3, out _, out _));
        }

        // 锚点 10：Spreads=null → ArgumentNullException
        [Test]
        public void GetCandidates_NullSpreads_ThrowsArgumentNullException()
        {
            var settings = new PsaSettings { RoundCount = 3, Spreads = null };
            Assert.Throws<ArgumentNullException>(
                () => PsaEngine.GetCandidates(50f, settings, 0, out _, out _));
        }

        // 锚点 10：Spreads 长度与 RoundCount 不匹配 → ArgumentException
        [Test]
        public void GetCandidates_LengthMismatch_ThrowsArgumentException()
        {
            var settings = new PsaSettings { RoundCount = 3, Spreads = new[] { 0.5f, 0.3f } };
            Assert.Throws<ArgumentException>(
                () => PsaEngine.GetCandidates(50f, settings, 0, out _, out _));
        }

        // 锚点 10：NextBase 任一参数为 0 → ArgumentOutOfRangeException
        [Test]
        public void NextBase_ZeroParam_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PsaEngine.NextBase(0f, 75f));
            Assert.Throws<ArgumentOutOfRangeException>(() => PsaEngine.NextBase(50f, 0f));
        }

        // RoundCount ≤ 0 → ArgumentException
        [Test]
        public void GetCandidates_ZeroRoundCount_ThrowsArgumentException()
        {
            var settings = new PsaSettings { RoundCount = 0, Spreads = new float[0] };
            Assert.Throws<ArgumentException>(
                () => PsaEngine.GetCandidates(50f, settings, 0, out _, out _));
        }

        // 使用到的 spread 越出 (0,1) → ArgumentException（0 与 1 两个边界）
        [Test]
        public void GetCandidates_SpreadOutOfOpenInterval_ThrowsArgumentException()
        {
            var zero = new PsaSettings { RoundCount = 1, Spreads = new[] { 0f } };
            Assert.Throws<ArgumentException>(
                () => PsaEngine.GetCandidates(50f, zero, 0, out _, out _));

            var one = new PsaSettings { RoundCount = 1, Spreads = new[] { 1f } };
            Assert.Throws<ArgumentException>(
                () => PsaEngine.GetCandidates(50f, one, 0, out _, out _));
        }

        // GetFinalInterval：center=0 → ArgumentOutOfRangeException
        [Test]
        public void GetFinalInterval_ZeroCenter_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => PsaEngine.GetFinalInterval(0f, PsaEngine.Normal, out _, out _));
        }

        // GetFinalInterval：Spreads=null → ArgumentNullException
        [Test]
        public void GetFinalInterval_NullSpreads_ThrowsArgumentNullException()
        {
            var settings = new PsaSettings { RoundCount = 3, Spreads = null };
            Assert.Throws<ArgumentNullException>(
                () => PsaEngine.GetFinalInterval(50f, settings, out _, out _));
        }

        // GetFinalInterval：长度不匹配 → ArgumentException
        [Test]
        public void GetFinalInterval_LengthMismatch_ThrowsArgumentException()
        {
            var settings = new PsaSettings { RoundCount = 7, Spreads = new[] { 0.05f } };
            Assert.Throws<ArgumentException>(
                () => PsaEngine.GetFinalInterval(50f, settings, out _, out _));
        }

        // GetFinalInterval：末轮 spread 越出 (0,1) → ArgumentException
        [Test]
        public void GetFinalInterval_LastSpreadOutOfOpenInterval_ThrowsArgumentException()
        {
            var settings = new PsaSettings { RoundCount = 1, Spreads = new[] { 1f } };
            Assert.Throws<ArgumentException>(
                () => PsaEngine.GetFinalInterval(50f, settings, out _, out _));
        }
    }
}