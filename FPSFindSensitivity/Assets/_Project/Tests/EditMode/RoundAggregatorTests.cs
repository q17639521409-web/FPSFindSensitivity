using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class RoundAggregatorTests
    {
        // 锚点 1（spec 2.4）：Shots 10+20、Hits 8+12、Score 100+200 → 求和；Accuracy=20/30
        [Test]
        public void Aggregate_TwoSegments_SumsCountsAndComputesAccuracy()
        {
            var segments = new[]
            {
                new SessionResult { Shots = 10, Hits = 8, Score = 100 },
                new SessionResult { Shots = 20, Hits = 12, Score = 200 }
            };

            var r = RoundAggregator.Aggregate(segments, 2);

            Assert.AreEqual(30, r.Shots);
            Assert.AreEqual(20, r.Hits);
            Assert.AreEqual(300, r.Score);
            // 浮点比率比较，容差 1e-9
            Assert.AreEqual(20.0 / 30.0, r.Accuracy, 1e-9);
        }

        // 锚点 2：到位时间按 Hits 加权 (300×2+600×1)/3=400
        [Test]
        public void Aggregate_TimeToHit_WeightedByHits()
        {
            var segments = new[]
            {
                new SessionResult { Shots = 2, Hits = 2, AvgTimeToHitMs = 300 },
                new SessionResult { Shots = 1, Hits = 1, AvgTimeToHitMs = 600 }
            };

            var r = RoundAggregator.Aggregate(segments, 2);

            Assert.AreEqual(400.0, r.AvgTimeToHitMs, 1e-9);
        }

        // 锚点 3a：过冲率按 EngagementCount 加权 (0.5×3+0.1×1)/4=0.4
        [Test]
        public void Aggregate_OvershootRate_WeightedByEngagements()
        {
            var segments = new[]
            {
                new SessionResult { EngagementCount = 3, OvershootRate = 0.5 },
                new SessionResult { EngagementCount = 1, OvershootRate = 0.1 }
            };

            var r = RoundAggregator.Aggregate(segments, 2);

            Assert.AreEqual(0.4, r.OvershootRate, 1e-9);
        }

        // 锚点 3b：欠冲率同法加权 (0.5×3+0.1×1)/4=0.4
        [Test]
        public void Aggregate_UndershootRate_WeightedByEngagements()
        {
            var segments = new[]
            {
                new SessionResult { EngagementCount = 3, UndershootRate = 0.5 },
                new SessionResult { EngagementCount = 1, UndershootRate = 0.1 }
            };

            var r = RoundAggregator.Aggregate(segments, 2);

            Assert.AreEqual(0.4, r.UndershootRate, 1e-9);
        }

        // 锚点 3c：平均落点同法加权 (0.6×3+0.2×1)/4=0.5
        [Test]
        public void Aggregate_MeanHitOffset_WeightedByEngagements()
        {
            var segments = new[]
            {
                new SessionResult { EngagementCount = 3, MeanHitOffset = 0.6 },
                new SessionResult { EngagementCount = 1, MeanHitOffset = 0.2 }
            };

            var r = RoundAggregator.Aggregate(segments, 2);

            Assert.AreEqual(0.5, r.MeanHitOffset, 1e-9);
        }

        // 锚点 4：全零段不除零，各比率/时间=0
        [Test]
        public void Aggregate_AllZeroSegments_RatesAndTimeAreZero()
        {
            var segments = new SessionResult[2]; // 全 default：Hits=0、EngagementCount=0

            var r = RoundAggregator.Aggregate(segments, 2);

            Assert.AreEqual(0.0, r.Accuracy, 1e-9);
            Assert.AreEqual(0.0, r.AvgTimeToHitMs, 1e-9);
            Assert.AreEqual(0.0, r.OvershootRate, 1e-9);
            Assert.AreEqual(0.0, r.UndershootRate, 1e-9);
            Assert.AreEqual(0.0, r.MeanHitOffset, 1e-9);
        }

        // 锚点 5：ExpiredTargets/DurationSeconds/EngagementCount 求和
        [Test]
        public void Aggregate_ExpiredDurationEngagement_Summed()
        {
            var segments = new[]
            {
                new SessionResult { ExpiredTargets = 2, DurationSeconds = 30f, EngagementCount = 3 },
                new SessionResult { ExpiredTargets = 3, DurationSeconds = 30f, EngagementCount = 1 }
            };

            var r = RoundAggregator.Aggregate(segments, 2);

            Assert.AreEqual(5, r.ExpiredTargets);
            // 30f+30f 浮点可精确表示，无需容差
            Assert.AreEqual(60f, r.DurationSeconds);
            Assert.AreEqual(4, r.EngagementCount);
        }

        // count < Length 时只聚合前 count 段
        [Test]
        public void Aggregate_CountLessThanLength_OnlyAggregatesPrefix()
        {
            var segments = new[]
            {
                new SessionResult { Shots = 10, Hits = 8, Score = 100 },
                new SessionResult { Shots = 99, Hits = 99, Score = 999 }
            };

            var r = RoundAggregator.Aggregate(segments, 1);

            Assert.AreEqual(10, r.Shots);
            Assert.AreEqual(100, r.Score);
        }

        // 锚点 6a：segments=null → ArgumentNullException
        [Test]
        public void Aggregate_NullSegments_ThrowsArgumentNull()
        {
            Assert.Throws<System.ArgumentNullException>(
                () => RoundAggregator.Aggregate(null, 1));
        }

        // 锚点 6b：count=0 → ArgumentOutOfRangeException
        [Test]
        public void Aggregate_CountZero_ThrowsArgumentOutOfRange()
        {
            var segments = new SessionResult[1];
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => RoundAggregator.Aggregate(segments, 0));
        }

        // 锚点 6c：count>Length → ArgumentOutOfRangeException
        [Test]
        public void Aggregate_CountGreaterThanLength_ThrowsArgumentOutOfRange()
        {
            var segments = new SessionResult[2];
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => RoundAggregator.Aggregate(segments, 3));
        }
    }
}