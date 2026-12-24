using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class ResultAdvisorTests
    {
        // 基准夹具（spec 2.2）：50 射 40 中，Accuracy=0.8，指标默认健康
        private static SessionResult MakeResult()
        {
            return new SessionResult
            {
                Shots = 50,
                Hits = 40,
                Accuracy = 0.8,
                Score = 3750,
                AvgTimeToHitMs = 450,
                DurationSeconds = 60f,
                OvershootRate = 0.05,
                UndershootRate = 0.05,
                MeanHitOffset = 0.3,
                ExpiredTargets = 0
            };
        }

        // 锚点 1：过冲 0.4 / 欠冲 0.1 → 建议更低灵敏度
        [Test]
        public void Build_HighOvershootLowUndershoot_SuggestsLower()
        {
            var r = MakeResult();
            r.OvershootRate = 0.4;
            r.UndershootRate = 0.1;
            StringAssert.Contains("更低", ResultAdvisor.Build(r).Suggestion);
        }

        // 锚点 2：欠冲 0.4 / 过冲 0.1 → 建议更高灵敏度
        [Test]
        public void Build_HighUndershootLowOvershoot_SuggestsHigher()
        {
            var r = MakeResult();
            r.UndershootRate = 0.4;
            r.OvershootRate = 0.1;
            StringAssert.Contains("更高", ResultAdvisor.Build(r).Suggestion);
        }

        // 锚点 3：两者 0.4 → 先练稳定性
        [Test]
        public void Build_BothHigh_SuggestsStability()
        {
            var r = MakeResult();
            r.OvershootRate = 0.4;
            r.UndershootRate = 0.4;
            StringAssert.Contains("稳定", ResultAdvisor.Build(r).Suggestion);
        }

        // 锚点 4：两者 0.05 → 保持当前灵敏度
        [Test]
        public void Build_BothLow_SuggestsKeep()
        {
            var r = MakeResult();
            r.OvershootRate = 0.05;
            r.UndershootRate = 0.05;
            StringAssert.Contains("保持", ResultAdvisor.Build(r).Suggestion);
        }

        // 锚点 5：Shots=0 特判 → 无射击建议，指标块全部"无数据"
        [Test]
        public void Build_ZeroShots_ReturnsNoShotAdvice()
        {
            var r = MakeResult();
            r.Shots = 0;
            r.Hits = 0;
            r.Accuracy = 0;
            var blocks = ResultAdvisor.Build(r);
            StringAssert.Contains("没有射击", blocks.Suggestion);
            Assert.AreEqual("无数据", blocks.OvershootText);
            Assert.AreEqual("本局未射击", blocks.ScoreText);
            Assert.AreEqual("无数据", blocks.SpeedText);
            Assert.AreEqual("无数据", blocks.UndershootText);
            Assert.AreEqual("无数据", blocks.OffsetText);
        }

        // 锚点 6：过冲 0.4 文案含"偏高"；0.1 不含（字符串精确匹配，无容差）
        [Test]
        public void Build_OvershootRate_ControlsTooHighWording()
        {
            var high = MakeResult();
            high.OvershootRate = 0.4;
            StringAssert.Contains("偏高", ResultAdvisor.Build(high).OvershootText);

            var low = MakeResult();
            low.OvershootRate = 0.1;
            StringAssert.DoesNotContain("偏高", ResultAdvisor.Build(low).OvershootText);
        }

        // 锚点 7a：MeanHitOffset=0.8 > 0.6 警戒线 → 文案含"边缘"
        [Test]
        public void Build_EdgeOffset_TextMentionsEdge()
        {
            var r = MakeResult();
            r.MeanHitOffset = 0.8;
            StringAssert.Contains("边缘", ResultAdvisor.Build(r).OffsetText);
        }

        // 锚点 7b：ExpiredTargets=3 → ScoreText 追加"过期靶 3"
        [Test]
        public void Build_ExpiredTargets_ScoreTextAppendsExpiredCount()
        {
            var r = MakeResult();
            r.ExpiredTargets = 3;
            StringAssert.Contains("过期靶 3", ResultAdvisor.Build(r).ScoreText);
        }
    }
}