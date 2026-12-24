using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class MetricsAnalyzerTests
    {
        // 合成数组锚点来自 spec M1-04 §3.3；计数为整数，精确断言无容差
        [Test]
        public void Overshoot_CrossOnce_Returns1()
        {
            var errors = new[] { 5f, 3f, 1f, -1f, -2f };
            Assert.AreEqual(1, MetricsAnalyzer.CountOvershoots(errors, errors.Length, 0.3f));
        }

        [Test]
        public void Overshoot_CleanFlick_Returns0()
        {
            var errors = new[] { 5f, 4f, 3f, 2f, 1f, 0.2f };
            Assert.AreEqual(0, MetricsAnalyzer.CountOvershoots(errors, errors.Length, 0.3f));
        }

        [Test]
        public void Overshoot_NoiseIgnored()
        {
            var errors = new[] { 0.1f, -0.1f, 0.05f };
            Assert.AreEqual(0, MetricsAnalyzer.CountOvershoots(errors, errors.Length, 0.3f));
        }

        [Test]
        public void Undershoot_StallThenResume_Returns1()
        {
            // dt=0.01 共 16 样本；前 11 个从 5 缓降到 4.9（v≈1°/s 停滞），
            // 第 12 个骤降到 0.5（v≈440°/s 再启动），其后 0.5,0.3,0.1,0
            var times = new float[16];
            var errors = new float[16];
            for (int i = 0; i < 16; i++) times[i] = i * 0.01f;
            for (int i = 0; i < 11; i++) errors[i] = 5f - i * 0.01f;
            errors[11] = 0.5f;
            errors[12] = 0.5f;
            errors[13] = 0.3f;
            errors[14] = 0.1f;
            errors[15] = 0f;

            Assert.AreEqual(1, MetricsAnalyzer.CountUndershoots(times, errors, 16,
                stallSpeed: 5f, resumeSpeed: 100f, minErrorDeg: 1f, minStallSeconds: 0.05f));
        }

        [Test]
        public void Undershoot_CleanFlick_Returns0()
        {
            // 16 样本 dt=0.01，误差从 5 匀速递减到 0（每步约 -0.33，v≈33°/s 无停滞）
            var times = new float[16];
            var errors = new float[16];
            for (int i = 0; i < 16; i++)
            {
                times[i] = i * 0.01f;
                errors[i] = 5f * (1f - i / 15f);
            }

            Assert.AreEqual(0, MetricsAnalyzer.CountUndershoots(times, errors, 16,
                stallSpeed: 5f, resumeSpeed: 100f, minErrorDeg: 1f, minStallSeconds: 0.05f));
        }

        [Test]
        public void HitOffset_Center_Returns0()
        {
            // 正中靶心，精确 0，容差 1e-9 仅防浮点实现差异
            Assert.AreEqual(0.0, MetricsAnalyzer.HitOffset(0f, 0f, 1f), 1e-9);
        }

        [Test]
        public void HitOffset_Edge_Returns1()
        {
            Assert.AreEqual(1.0, MetricsAnalyzer.HitOffset(1f, 0f, 1f), 1e-9);
        }

        [Test]
        public void HitOffset_BeyondEdge_Clamped()
        {
            Assert.AreEqual(1.0, MetricsAnalyzer.HitOffset(2f, 0f, 1f), 1e-9);
        }

        [Test]
        public void CountOvershoots_CountExceedsArrayLength_ThrowsArgumentOutOfRangeException()
        {
            var errors = new[] { 1f, -1f };
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MetricsAnalyzer.CountOvershoots(errors, 3, 0.3f));
        }

        [Test]
        public void CountOvershoots_NegativeCount_ThrowsArgumentOutOfRangeException()
        {
            var errors = new[] { 1f, -1f };
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MetricsAnalyzer.CountOvershoots(errors, -1, 0.3f));
        }

        [Test]
        public void CountOvershoots_NegativeNoise_ThrowsArgumentOutOfRangeException()
        {
            var errors = new[] { 1f, -1f };
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MetricsAnalyzer.CountOvershoots(errors, 2, -0.1f));
        }

        [Test]
        public void CountOvershoots_NullErrors_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(
                () => MetricsAnalyzer.CountOvershoots(null, 0, 0.3f));
        }

        [Test]
        public void CountUndershoots_NullTimes_ThrowsArgumentNullException()
        {
            var errors = new[] { 1f, 0f };
            Assert.Throws<ArgumentNullException>(
                () => MetricsAnalyzer.CountUndershoots(null, errors, 2, 5f, 100f, 1f, 0.05f));
        }

        [Test]
        public void CountUndershoots_NegativeStallSpeed_ThrowsArgumentOutOfRangeException()
        {
            var times = new[] { 0f, 0.01f };
            var errors = new[] { 1f, 0f };
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MetricsAnalyzer.CountUndershoots(times, errors, 2, -5f, 100f, 1f, 0.05f));
        }

        [Test]
        public void HitOffset_ZeroRadius_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => MetricsAnalyzer.HitOffset(0f, 0f, 0f));
        }
    }
}