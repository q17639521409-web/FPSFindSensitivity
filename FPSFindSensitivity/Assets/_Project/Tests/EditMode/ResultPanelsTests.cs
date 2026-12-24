using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class ResultPanelsTests
    {
        // 基准夹具（spec 2.2 锚点 1）：10 射 8 中，指标健康
        private static SessionResult MakeResult()
        {
            return new SessionResult
            {
                Shots = 10,
                Hits = 8,
                Score = 750,
                Accuracy = 0.8,
                AvgTimeToHitMs = 350,
                DurationSeconds = 60f,
                OvershootRate = 0.1,
                UndershootRate = 0.1,
                MeanHitOffset = 0.3
            };
        }

        // 锚点 1：健康局 → Value 格式化与 Hint 分支正确（P0 用同式比较避免文化差异）
        [Test]
        public void Build_HealthyRound_FormatsValuesAndHints()
        {
            var r = MakeResult();
            var panels = ResultPanels.Build(r);
            Assert.AreEqual("750", panels.Score.Value);
            Assert.AreEqual(r.Accuracy.ToString("P0"), panels.Accuracy.Value);
            Assert.AreEqual("出手很快", panels.Speed.Hint);
            Assert.AreEqual("控制良好", panels.Overshoot.Hint);
            Assert.AreEqual("控制良好", panels.Undershoot.Hint);
            Assert.AreEqual("落点集中", panels.Offset.Hint);
            Assert.AreEqual("保持住", panels.Accuracy.Hint);
        }

        // 锚点 2a：过冲 0.4 > 0.25 → 提示更低灵敏度
        [Test]
        public void Build_HighOvershoot_HintSuggestsLower()
        {
            var r = MakeResult();
            r.OvershootRate = 0.4;
            StringAssert.Contains("更低", ResultPanels.Build(r).Overshoot.Hint);
        }

        // 锚点 2b：欠冲 0.4 > 0.25 → 提示更高灵敏度
        [Test]
        public void Build_HighUndershoot_HintSuggestsHigher()
        {
            var r = MakeResult();
            r.UndershootRate = 0.4;
            StringAssert.Contains("更高", ResultPanels.Build(r).Undershoot.Hint);
        }

        // 锚点 3：Shots=0 → 无射击特判，Speed/Offset 无命中为 "—"
        [Test]
        public void Build_ZeroShots_ReturnsNoShotHints()
        {
            var r = MakeResult();
            r.Shots = 0;
            r.Hits = 0;
            r.Accuracy = 0;
            var panels = ResultPanels.Build(r);
            Assert.AreEqual("没有射击记录", panels.Score.Hint);
            Assert.AreEqual(0d.ToString("P0"), panels.Accuracy.Value);
            Assert.AreEqual("—", panels.Accuracy.Hint);
            Assert.AreEqual("—", panels.Speed.Hint);
            Assert.AreEqual("—", panels.Offset.Hint);
        }

        // 锚点 4：平均到位 500ms ≥ 400 → 练启动速度
        [Test]
        public void Build_SlowTimeToHit_HintSuggestsPractice()
        {
            var r = MakeResult();
            r.AvgTimeToHitMs = 500;
            Assert.AreEqual("练启动速度", ResultPanels.Build(r).Speed.Hint);
        }

        // 锚点 5：落点 0.8 > 0.6 → 文案含"落点偏散"
        [Test]
        public void Build_ScatteredOffset_HintMentionsScatter()
        {
            var r = MakeResult();
            r.MeanHitOffset = 0.8;
            StringAssert.Contains("落点偏散", ResultPanels.Build(r).Offset.Hint);
        }

        // 锚点 6：六个面板 Title 均非空且互不相同
        [Test]
        public void Build_AllPanels_TitlesNonEmptyAndDistinct()
        {
            var p = ResultPanels.Build(MakeResult());
            var titles = new[]
            {
                p.Score.Title, p.Accuracy.Title, p.Speed.Title,
                p.Overshoot.Title, p.Undershoot.Title, p.Offset.Title
            };
            foreach (var t in titles)
            {
                Assert.IsFalse(string.IsNullOrEmpty(t));
            }
            CollectionAssert.AllItemsAreUnique(titles);
        }
    }
}