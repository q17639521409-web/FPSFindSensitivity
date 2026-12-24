using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class FlickSpawnTests
    {
        // 验证锚点 minX=-6 / maxX=6 / jitter=1（spec M1-05）；固定种子保证可复现
        private const float MinX = -6f;
        private const float MaxX = 6f;
        private const float Jitter = 1f;

        [Test]
        public void NextX_LeftSide_SamplesWithinLeftEdgeBand()
        {
            var rng = new System.Random(42);
            for (int i = 0; i < 100; i++)
            {
                float x = FlickSpawn.NextX(MinX, MaxX, Jitter, true, rng);
                // 闭区间端点断言：偏移非负且不超过 jitter，无浮点越界，容差 0
                Assert.GreaterOrEqual(x, MinX);
                Assert.LessOrEqual(x, MinX + Jitter);
            }
        }

        [Test]
        public void NextX_RightSide_SamplesWithinRightEdgeBand()
        {
            var rng = new System.Random(42);
            for (int i = 0; i < 100; i++)
            {
                float x = FlickSpawn.NextX(MinX, MaxX, Jitter, false, rng);
                Assert.GreaterOrEqual(x, MaxX - Jitter);
                Assert.LessOrEqual(x, MaxX);
            }
        }

        [Test]
        public void NextX_SameSeed_SameSequence()
        {
            var rng1 = new System.Random(42);
            var rng2 = new System.Random(42);
            for (int i = 0; i < 50; i++)
            {
                bool left = i % 2 == 0;
                float x1 = FlickSpawn.NextX(MinX, MaxX, Jitter, left, rng1);
                float x2 = FlickSpawn.NextX(MinX, MaxX, Jitter, left, rng2);
                // 同种子同调用序列应逐位一致，容差 0
                Assert.AreEqual(x1, x2);
            }
        }

        [Test]
        public void NextX_ZeroJitter_ReturnsExactEdge()
        {
            var rng = new System.Random(42);
            for (int i = 0; i < 10; i++)
            {
                // jitter=0 时偏移恒 0，精确等于边缘值，容差 0
                Assert.AreEqual(MinX, FlickSpawn.NextX(MinX, MaxX, 0f, true, rng));
                Assert.AreEqual(MaxX, FlickSpawn.NextX(MinX, MaxX, 0f, false, rng));
            }
        }

        [Test]
        public void NextX_MinXGreaterThanMaxX_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FlickSpawn.NextX(6f, -6f, Jitter, true, new System.Random(42)));
        }

        [Test]
        public void NextX_MinXEqualsMaxX_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FlickSpawn.NextX(6f, 6f, Jitter, true, new System.Random(42)));
        }

        [Test]
        public void NextX_NegativeJitter_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FlickSpawn.NextX(MinX, MaxX, -0.1f, true, new System.Random(42)));
        }

        [Test]
        public void NextX_JitterExceedsRange_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FlickSpawn.NextX(MinX, MaxX, MaxX - MinX + 0.1f, true, new System.Random(42)));
        }

        [Test]
        public void NextX_NullRng_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                FlickSpawn.NextX(MinX, MaxX, Jitter, true, null));
        }
    }
}