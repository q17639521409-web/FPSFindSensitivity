using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class ResultAdvisorRoundTests
    {
        // 整轮总体夹具：指标健康，六块文案走常规分支
        private static SessionResult MakeOverall()
        {
            return new SessionResult
            {
                Shots = 30,
                Hits = 20,
                Accuracy = 20.0 / 30.0,
                Score = 300,
                AvgTimeToHitMs = 450,
                DurationSeconds = 90f,
                OvershootRate = 0.05,
                UndershootRate = 0.05,
                MeanHitOffset = 0.3
            };
        }

        private static SessionResult[] MakeSegments()
        {
            return new[]
            {
                new SessionResult { Shots = 10, Hits = 8, Accuracy = 0.8, Score = 100 },
                new SessionResult { Shots = 20, Hits = 12, Accuracy = 0.6, Score = 200 }
            };
        }

        // 锚点 1（spec 2.5）：两段带名 → SegmentText 含名称与得分
        [Test]
        public void BuildRound_TwoNamedSegments_SegmentTextContainsNamesAndScores()
        {
            var blocks = ResultAdvisor.BuildRound(MakeOverall(), MakeSegments(), 2,
                new[] { "静态网格", "极速单靶" });

            StringAssert.Contains("分项成绩", blocks.SegmentText);
            StringAssert.Contains("静态网格", blocks.SegmentText);
            StringAssert.Contains("极速单靶", blocks.SegmentText);
            StringAssert.Contains("100", blocks.SegmentText);
            StringAssert.Contains("200", blocks.SegmentText);
        }

        // 锚点 2：names=null → "项目{i+1}"兜底
        [Test]
        public void BuildRound_NullNames_FallsBackToProjectIndex()
        {
            var blocks = ResultAdvisor.BuildRound(MakeOverall(), MakeSegments(), 2, null);

            StringAssert.Contains("项目1", blocks.SegmentText);
            StringAssert.Contains("项目2", blocks.SegmentText);
        }

        // names 长度不足：缺失条目按 null 兜底
        [Test]
        public void BuildRound_ShortNames_MissingEntriesFallBack()
        {
            var blocks = ResultAdvisor.BuildRound(MakeOverall(), MakeSegments(), 2,
                new[] { "静态网格" });

            StringAssert.Contains("静态网格", blocks.SegmentText);
            StringAssert.Contains("项目2", blocks.SegmentText);
        }

        // 锚点 3a：Build 单局两处 return 的 SegmentText 均为空串
        [Test]
        public void Build_SingleSession_SegmentTextIsEmpty()
        {
            Assert.AreEqual(string.Empty, ResultAdvisor.Build(MakeOverall()).SegmentText);

            var zeroShots = MakeOverall();
            zeroShots.Shots = 0;
            zeroShots.Hits = 0;
            Assert.AreEqual(string.Empty, ResultAdvisor.Build(zeroShots).SegmentText);
        }

        // 锚点 3b：BuildRound 其余六块与 Build(overall) 完全一致
        [Test]
        public void BuildRound_OtherSixBlocks_MatchBuild()
        {
            var overall = MakeOverall();
            var expected = ResultAdvisor.Build(overall);
            var actual = ResultAdvisor.BuildRound(overall, MakeSegments(), 2, null);

            Assert.AreEqual(expected.ScoreText, actual.ScoreText);
            Assert.AreEqual(expected.SpeedText, actual.SpeedText);
            Assert.AreEqual(expected.OvershootText, actual.OvershootText);
            Assert.AreEqual(expected.UndershootText, actual.UndershootText);
            Assert.AreEqual(expected.OffsetText, actual.OffsetText);
            Assert.AreEqual(expected.Suggestion, actual.Suggestion);
        }

        // 守卫与 RoundAggregator 一致：null / count 越界抛异常
        [Test]
        public void BuildRound_InvalidArguments_Throw()
        {
            var overall = MakeOverall();
            Assert.Throws<System.ArgumentNullException>(
                () => ResultAdvisor.BuildRound(overall, null, 1, null));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => ResultAdvisor.BuildRound(overall, MakeSegments(), 0, null));
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => ResultAdvisor.BuildRound(overall, MakeSegments(), 3, null));
        }
    }
}