using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class SpawnSamplerTests
    {
        // 固定种子保证可复现（spec M1-03b）；占位数组给足容量、计数为 0 表示无占位
        private static readonly float[] EmptyX = new float[8];
        private static readonly float[] EmptyY = new float[8];

        [Test]
        public void TrySample_EmptyOccupied_ReturnsTrue_WithinBounds()
        {
            bool ok = SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 0.75f,
                EmptyX, EmptyY, 0, 32, new System.Random(42), out float x, out float y);

            Assert.IsTrue(ok);
            Assert.GreaterOrEqual(x, -6f);
            Assert.LessOrEqual(x, 6f);
            Assert.GreaterOrEqual(y, 0.8f);
            Assert.LessOrEqual(y, 3.2f);
        }

        [Test]
        public void TrySample_WithOccupied_RespectsMinDistance()
        {
            var occX = new[] { 0f };
            var occY = new[] { 2f };

            bool ok = SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 1.5f,
                occX, occY, 1, 64, new System.Random(42), out float x, out float y);

            Assert.IsTrue(ok);
            // 与采样内部同一平方距判定，无浮点开方误差，无需容差
            float dx = x - 0f, dy = y - 2f;
            Assert.GreaterOrEqual(dx * dx + dy * dy, 1.5f * 1.5f);
        }

        [Test]
        public void TrySample_ImpossibleArea_ReturnsFalse()
        {
            var occX = new[] { 0.5f };
            var occY = new[] { 0.5f };

            bool ok = SpawnSampler.TrySample(0f, 1f, 0f, 1f, 10f,
                occX, occY, 1, 32, new System.Random(42), out float x, out float y);

            Assert.IsFalse(ok);
            // 失败时输出最后候选，仍应落在区域内
            Assert.GreaterOrEqual(x, 0f);
            Assert.LessOrEqual(x, 1f);
            Assert.GreaterOrEqual(y, 0f);
            Assert.LessOrEqual(y, 1f);
        }

        [Test]
        public void TrySample_SameSeed_SameResult()
        {
            var occX = new[] { 0f };
            var occY = new[] { 2f };

            bool ok1 = SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 1.5f,
                occX, occY, 1, 64, new System.Random(42), out float x1, out float y1);
            bool ok2 = SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 1.5f,
                occX, occY, 1, 64, new System.Random(42), out float x2, out float y2);

            Assert.AreEqual(ok1, ok2);
            // 同种子同调用序列应逐位一致，容差 0
            Assert.AreEqual(x1, x2);
            Assert.AreEqual(y1, y2);
        }

        [Test]
        public void TrySample_MinXGreaterThanMaxX_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SpawnSampler.TrySample(6f, -6f, 0.8f, 3.2f, 0.75f,
                EmptyX, EmptyY, 0, 32, new System.Random(42), out _, out _));
        }

        [Test]
        public void TrySample_ZeroMaxAttempts_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 0.75f,
                EmptyX, EmptyY, 0, 0, new System.Random(42), out _, out _));
        }

        [Test]
        public void TrySample_NullRng_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 0.75f,
                EmptyX, EmptyY, 0, 32, null, out _, out _));
        }

        [Test]
        public void TrySample_NegativeMinDistance_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, -0.1f,
                EmptyX, EmptyY, 0, 32, new System.Random(42), out _, out _));
        }

        [Test]
        public void TrySample_OccupiedCountExceedsArrayLength_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 0.75f,
                EmptyX, EmptyY, 9, 32, new System.Random(42), out _, out _));
        }

        [Test]
        public void TrySample_NegativeOccupiedCount_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SpawnSampler.TrySample(-6f, 6f, 0.8f, 3.2f, 0.75f,
                EmptyX, EmptyY, -1, 32, new System.Random(42), out _, out _));
        }
    }
}