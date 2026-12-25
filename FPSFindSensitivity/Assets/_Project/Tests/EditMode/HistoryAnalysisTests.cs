using System;
using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class HistoryAnalysisTests
    {
        // 浮点断言统一容差：纯统计只做加除，1e-9 足够严格
        private const double Tol = 1e-9;

        /// <summary>构造可配 SessionRecord（列表头部最旧、尾部最新，由 Hist 保证顺序）。</summary>
        private static SessionRecord Rec(
            string mode = "training",
            double accuracy = 0.0,
            int score = 0,
            double chosen = 0.0,
            double center = 0.0,
            double low = 0.0,
            double high = 0.0)
        {
            return new SessionRecord
            {
                mode = mode,
                result = new SessionResult { Accuracy = accuracy, Score = score },
                chosenCmPer360 = chosen,
                centerCmPer360 = center,
                lowCmPer360 = low,
                highCmPer360 = high,
            };
        }

        /// <summary>按传入顺序组装历史（参数序即时间序：头旧尾新）。</summary>
        private static HistoryData Hist(params SessionRecord[] records)
        {
            var data = new HistoryData();
            for (int i = 0; i < records.Length; i++) data.sessions.Add(records[i]);
            return data;
        }

        // ---------- LatestChosenCmPer360 ----------

        [Test]
        public void LatestChosenCmPer360_NullOrEmpty_ReturnsZero()
        {
            Assert.AreEqual(0.0, HistoryAnalysis.LatestChosenCmPer360(null), Tol);
            Assert.AreEqual(0.0, HistoryAnalysis.LatestChosenCmPer360(new HistoryData { sessions = null }), Tol);
            Assert.AreEqual(0.0, HistoryAnalysis.LatestChosenCmPer360(new HistoryData()), Tol);
        }

        [Test]
        public void LatestChosenCmPer360_TrailingZeros_SkipsToLastNonZero()
        {
            // 锚点 2：[47.5, 0, 0] → 47.5（从尾跳过未选记录的 0）
            var data = Hist(Rec(chosen: 47.5), Rec(chosen: 0.0), Rec(chosen: 0.0));
            Assert.AreEqual(47.5, HistoryAnalysis.LatestChosenCmPer360(data), Tol);
        }

        [Test]
        public void LatestChosenCmPer360_MultipleNonZero_ReturnsNewest()
        {
            // 锚点 3：[40, 47.5, 52] → 52（取最新非零而非最大）
            var data = Hist(Rec(chosen: 40.0), Rec(chosen: 47.5), Rec(chosen: 52.0));
            Assert.AreEqual(52.0, HistoryAnalysis.LatestChosenCmPer360(data), Tol);
        }

        [Test]
        public void LatestChosenCmPer360_AllZero_ReturnsZero()
        {
            var data = Hist(Rec(chosen: 0.0), Rec(chosen: 0.0), Rec(chosen: 0.0));
            Assert.AreEqual(0.0, HistoryAnalysis.LatestChosenCmPer360(data), Tol);
        }

        // ---------- CountSessions ----------

        [Test]
        public void CountSessions_NullOrEmpty_ReturnsZero()
        {
            Assert.AreEqual(0, HistoryAnalysis.CountSessions(null));
            Assert.AreEqual(0, HistoryAnalysis.CountSessions(new HistoryData { sessions = null }));
            Assert.AreEqual(0, HistoryAnalysis.CountSessions(new HistoryData()));
        }

        [Test]
        public void CountSessions_ThreeRecords_ReturnsThree()
        {
            var data = Hist(Rec(), Rec(), Rec());
            Assert.AreEqual(3, HistoryAnalysis.CountSessions(data));
        }

        // ---------- CountByMode ----------

        [Test]
        public void CountByMode_MixedModes_CountsExactOrdinalMatch()
        {
            // 锚点 6：2 training + 1 quick + 1 normal
            var data = Hist(Rec(mode: "training"), Rec(mode: "quick"), Rec(mode: "training"), Rec(mode: "normal"));
            Assert.AreEqual(2, HistoryAnalysis.CountByMode(data, "training"));
            Assert.AreEqual(1, HistoryAnalysis.CountByMode(data, "quick"));
            Assert.AreEqual(1, HistoryAnalysis.CountByMode(data, "normal"));
            Assert.AreEqual(0, HistoryAnalysis.CountByMode(data, "other"));
            // ordinal 精确匹配：大小写不同不算命中
            Assert.AreEqual(0, HistoryAnalysis.CountByMode(data, "Training"));
        }

        [Test]
        public void CountByMode_NullModeOrNullData_ReturnsZero()
        {
            var data = Hist(Rec(mode: "training"));
            Assert.AreEqual(0, HistoryAnalysis.CountByMode(data, null));
            Assert.AreEqual(0, HistoryAnalysis.CountByMode(null, "training"));
        }

        // ---------- LatestFinderInterval ----------

        [Test]
        public void LatestFinderInterval_OnlyTraining_ReturnsFalseWithZeroOuts()
        {
            // 锚点 7：training 即使区间字段非零也不算查找记录
            var data = Hist(Rec(mode: "training", center: 50.0, low: 48.0, high: 52.0));
            double center, low, high;
            Assert.IsFalse(HistoryAnalysis.LatestFinderInterval(data, out center, out low, out high));
            Assert.AreEqual(0.0, center, Tol);
            Assert.AreEqual(0.0, low, Tol);
            Assert.AreEqual(0.0, high, Tol);
        }

        [Test]
        public void LatestFinderInterval_QuickThenNormal_ReturnsNewestNormal()
        {
            // 锚点 8：旧 quick(48, 44.4, 51.6) + 新 normal(50, 48.75, 51.25) → 取新 normal
            var data = Hist(
                Rec(mode: "quick", center: 48.0, low: 44.4, high: 51.6),
                Rec(mode: "normal", center: 50.0, low: 48.75, high: 51.25));
            double center, low, high;
            Assert.IsTrue(HistoryAnalysis.LatestFinderInterval(data, out center, out low, out high));
            Assert.AreEqual(50.0, center, Tol);
            Assert.AreEqual(48.75, low, Tol);
            Assert.AreEqual(51.25, high, Tol);
        }

        [Test]
        public void LatestFinderInterval_NewestQuickInvalidLow_FallsBackToOlderNormal()
        {
            // 锚点 9：最新 quick 的 low=0 无效 → 跳过，回退到更旧的有效 normal
            var data = Hist(
                Rec(mode: "normal", center: 50.0, low: 48.75, high: 51.25),
                Rec(mode: "quick", center: 47.0, low: 0.0, high: 52.0));
            double center, low, high;
            Assert.IsTrue(HistoryAnalysis.LatestFinderInterval(data, out center, out low, out high));
            Assert.AreEqual(50.0, center, Tol);
            Assert.AreEqual(48.75, low, Tol);
            Assert.AreEqual(51.25, high, Tol);
        }

        [Test]
        public void LatestFinderInterval_NullOrEmpty_ReturnsFalseWithZeroOuts()
        {
            double center, low, high;
            Assert.IsFalse(HistoryAnalysis.LatestFinderInterval(null, out center, out low, out high));
            Assert.AreEqual(0.0, center, Tol);
            Assert.AreEqual(0.0, low, Tol);
            Assert.AreEqual(0.0, high, Tol);
            Assert.IsFalse(HistoryAnalysis.LatestFinderInterval(new HistoryData(), out center, out low, out high));
            Assert.AreEqual(0.0, center, Tol);
            Assert.AreEqual(0.0, low, Tol);
            Assert.AreEqual(0.0, high, Tol);
        }

        // ---------- AverageAccuracy ----------

        [Test]
        public void AverageAccuracy_LastTwoOfThree_ReturnsTailMean()
        {
            // 锚点 10：[0.5, 0.7, 0.9] lastN=2 → (0.7+0.9)/2 = 0.8
            var data = Hist(Rec(accuracy: 0.5), Rec(accuracy: 0.7), Rec(accuracy: 0.9));
            Assert.AreEqual(0.8, HistoryAnalysis.AverageAccuracy(data, 2), Tol);
        }

        [Test]
        public void AverageAccuracy_LastNExceedsCount_UsesAllRecords()
        {
            // 锚点 11：2 条 [0.4, 0.6] lastN=10 → 0.5
            var data = Hist(Rec(accuracy: 0.4), Rec(accuracy: 0.6));
            Assert.AreEqual(0.5, HistoryAnalysis.AverageAccuracy(data, 10), Tol);
        }

        [Test]
        public void AverageAccuracy_NullOrEmpty_ReturnsZero()
        {
            Assert.AreEqual(0.0, HistoryAnalysis.AverageAccuracy(null, 5), Tol);
            Assert.AreEqual(0.0, HistoryAnalysis.AverageAccuracy(new HistoryData { sessions = null }, 5), Tol);
            Assert.AreEqual(0.0, HistoryAnalysis.AverageAccuracy(new HistoryData(), 5), Tol);
        }

        [Test]
        public void AverageAccuracy_LastNBelowOne_ThrowsArgumentOutOfRangeException()
        {
            var data = Hist(Rec(accuracy: 0.5));
            Assert.Throws<ArgumentOutOfRangeException>(() => HistoryAnalysis.AverageAccuracy(data, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => HistoryAnalysis.AverageAccuracy(data, -1));
            // 校验先于空历史短路：空历史 + 非法 lastN 仍应抛
            Assert.Throws<ArgumentOutOfRangeException>(() => HistoryAnalysis.AverageAccuracy(null, 0));
        }

        // ---------- BestScore ----------

        [Test]
        public void BestScore_MixedScores_ReturnsMax()
        {
            // 锚点 12：[100, 300, 200] → 300
            var data = Hist(Rec(score: 100), Rec(score: 300), Rec(score: 200));
            Assert.AreEqual(300, HistoryAnalysis.BestScore(data));
        }

        [Test]
        public void BestScore_NullOrEmpty_ReturnsZero()
        {
            Assert.AreEqual(0, HistoryAnalysis.BestScore(null));
            Assert.AreEqual(0, HistoryAnalysis.BestScore(new HistoryData { sessions = null }));
            Assert.AreEqual(0, HistoryAnalysis.BestScore(new HistoryData()));
        }

        // ---------- GetRecent ----------

        [Test]
        public void GetRecent_VariousIndices_ReturnsExpectedRecordOrNull()
        {
            // 锚点 13：3 条 [a, b, c]：0→c、2→a、3→null、-1→null
            var a = Rec(mode: "training");
            var b = Rec(mode: "quick");
            var c = Rec(mode: "normal");
            var data = Hist(a, b, c);
            Assert.AreSame(c, HistoryAnalysis.GetRecent(data, 0));
            Assert.AreSame(b, HistoryAnalysis.GetRecent(data, 1));
            Assert.AreSame(a, HistoryAnalysis.GetRecent(data, 2));
            Assert.IsNull(HistoryAnalysis.GetRecent(data, 3));
            Assert.IsNull(HistoryAnalysis.GetRecent(data, -1));
        }

        [Test]
        public void GetRecent_NullOrEmpty_ReturnsNull()
        {
            Assert.IsNull(HistoryAnalysis.GetRecent(null, 0));
            Assert.IsNull(HistoryAnalysis.GetRecent(new HistoryData { sessions = null }, 0));
            Assert.IsNull(HistoryAnalysis.GetRecent(new HistoryData(), 0));
        }

        // ---------- 只读性 ----------

        [Test]
        public void AllMethods_AnyInput_DoNotMutateHistory()
        {
            var data = Hist(
                Rec(mode: "quick", accuracy: 0.5, score: 100, chosen: 47.5, center: 48.0, low: 44.4, high: 51.6),
                Rec(mode: "training", accuracy: 0.7, score: 300));
            int countBefore = data.sessions.Count;
            var first = data.sessions[0];
            var second = data.sessions[1];

            HistoryAnalysis.LatestChosenCmPer360(data);
            HistoryAnalysis.CountSessions(data);
            HistoryAnalysis.CountByMode(data, "quick");
            double center, low, high;
            HistoryAnalysis.LatestFinderInterval(data, out center, out low, out high);
            HistoryAnalysis.AverageAccuracy(data, 10);
            HistoryAnalysis.BestScore(data);
            HistoryAnalysis.GetRecent(data, 0);

            Assert.AreEqual(countBefore, data.sessions.Count);
            Assert.AreSame(first, data.sessions[0]);
            Assert.AreSame(second, data.sessions[1]);
            Assert.AreEqual(47.5, first.chosenCmPer360, Tol);
            Assert.AreEqual(0.5, first.result.Accuracy, Tol);
            Assert.AreEqual(300, second.result.Score);
        }

        // ---------- RecentSeries ----------

        [Test]
        public void RecentSeries_NullData_ReturnsZero()
        {
            // 锚点 1：data=null → 0
            var output = new HistoryPoint[5];
            Assert.AreEqual(0, HistoryAnalysis.RecentSeries(null, 3, output));
        }

        [Test]
        public void RecentSeries_NullSessions_ReturnsZero()
        {
            // 锚点 2：sessions=null → 0
            var output = new HistoryPoint[5];
            Assert.AreEqual(0, HistoryAnalysis.RecentSeries(new HistoryData { sessions = null }, 3, output));
        }

        [Test]
        public void RecentSeries_NullOutput_ReturnsZero()
        {
            // 锚点 3：output=null → 0
            var data = Hist(Rec());
            Assert.AreEqual(0, HistoryAnalysis.RecentSeries(data, 3, null));
        }

        [Test]
        public void RecentSeries_NBelowOne_ReturnsZero()
        {
            // 锚点 4：n=0 与 n=-1 → 0
            var data = Hist(Rec(), Rec());
            var output = new HistoryPoint[5];
            Assert.AreEqual(0, HistoryAnalysis.RecentSeries(data, 0, output));
            Assert.AreEqual(0, HistoryAnalysis.RecentSeries(data, -1, output));
        }

        [Test]
        public void RecentSeries_EmptyList_ReturnsZero()
        {
            // 锚点 5：空列表 → 0
            var output = new HistoryPoint[5];
            Assert.AreEqual(0, HistoryAnalysis.RecentSeries(new HistoryData(), 3, output));
        }

        [Test]
        public void RecentSeries_ThreeRecordsNTwo_TakesTailOldestToNewest()
        {
            // 锚点 6：[a,b,c] n=2 → 返回 2，output[0]=b、output[1]=c（最旧→最新）
            var data = Hist(
                Rec(mode: "quick", accuracy: 0.1, center: 10.0),
                Rec(mode: "quick", accuracy: 0.2, center: 20.0),
                Rec(mode: "quick", accuracy: 0.3, center: 30.0));
            var output = new HistoryPoint[5];
            Assert.AreEqual(2, HistoryAnalysis.RecentSeries(data, 2, output));
            Assert.AreEqual(20.0, output[0].cmPer360, Tol);
            Assert.AreEqual(30.0, output[1].cmPer360, Tol);
        }

        [Test]
        public void RecentSeries_NExceedsCount_TakesAll()
        {
            // 锚点 7：n 大于总数 → 全取
            var data = Hist(Rec(accuracy: 0.1), Rec(accuracy: 0.2), Rec(accuracy: 0.3));
            var output = new HistoryPoint[10];
            Assert.AreEqual(3, HistoryAnalysis.RecentSeries(data, 10, output));
            Assert.AreEqual(0.1, output[0].accuracy, Tol);
            Assert.AreEqual(0.3, output[2].accuracy, Tol);
        }

        [Test]
        public void RecentSeries_OutputShorterThanN_WritesOnlyNewest()
        {
            // 锚点 8：output.Length=1 且 n=5 → take=min(5,3,1)=1，只写最新一条
            var data = Hist(Rec(accuracy: 0.1), Rec(accuracy: 0.2), Rec(accuracy: 0.9));
            var output = new HistoryPoint[1];
            Assert.AreEqual(1, HistoryAnalysis.RecentSeries(data, 5, output));
            Assert.AreEqual(0.9, output[0].accuracy, Tol);
        }

        [Test]
        public void RecentSeries_QuickRecord_IsFinderWithCenterAndInterval()
        {
            // 锚点 9：quick → isFinder=true、cm=center、low/high 原样
            var data = Hist(Rec(mode: "quick", center: 48.0, low: 44.4, high: 51.6));
            var output = new HistoryPoint[1];
            Assert.AreEqual(1, HistoryAnalysis.RecentSeries(data, 1, output));
            Assert.IsTrue(output[0].isFinder);
            Assert.AreEqual(48.0, output[0].cmPer360, Tol);
            Assert.AreEqual(44.4, output[0].lowCmPer360, Tol);
            Assert.AreEqual(51.6, output[0].highCmPer360, Tol);
        }

        [Test]
        public void RecentSeries_NormalRecord_IsFinderTrue()
        {
            // 锚点 10：normal 同样 isFinder=true
            var data = Hist(Rec(mode: "normal", center: 50.0, low: 48.75, high: 51.25));
            var output = new HistoryPoint[1];
            Assert.AreEqual(1, HistoryAnalysis.RecentSeries(data, 1, output));
            Assert.IsTrue(output[0].isFinder);
            Assert.AreEqual(50.0, output[0].cmPer360, Tol);
            Assert.AreEqual(48.75, output[0].lowCmPer360, Tol);
            Assert.AreEqual(51.25, output[0].highCmPer360, Tol);
        }

        [Test]
        public void RecentSeries_TrainingRecord_UsesPlayedAndZeroInterval()
        {
            // 锚点 11：training → isFinder=false、cm=playedCmPer360、low=high=0
            // 区间字段故意填非零脏数据，验证训练分支强制归零
            var rec = new SessionRecord
            {
                mode = "training",
                result = new SessionResult { Accuracy = 0.65 },
                playedCmPer360 = 43.2,
                centerCmPer360 = 99.0,
                lowCmPer360 = 90.0,
                highCmPer360 = 110.0,
            };
            var output = new HistoryPoint[1];
            Assert.AreEqual(1, HistoryAnalysis.RecentSeries(Hist(rec), 1, output));
            Assert.IsFalse(output[0].isFinder);
            Assert.AreEqual(43.2, output[0].cmPer360, Tol);
            Assert.AreEqual(0.0, output[0].lowCmPer360, Tol);
            Assert.AreEqual(0.0, output[0].highCmPer360, Tol);
        }

        [Test]
        public void RecentSeries_NullRecordInList_SkippedReturnsValidCount()
        {
            // 锚点 12：[a,null,b,null,c] → 跳过 null，返回有效条数 3，紧凑写入
            var data = Hist(
                Rec(mode: "quick", accuracy: 0.1),
                null,
                Rec(mode: "quick", accuracy: 0.2),
                null,
                Rec(mode: "quick", accuracy: 0.3));
            var output = new HistoryPoint[5];
            Assert.AreEqual(3, HistoryAnalysis.RecentSeries(data, 5, output));
            Assert.AreEqual(0.1, output[0].accuracy, Tol);
            Assert.AreEqual(0.2, output[1].accuracy, Tol);
            Assert.AreEqual(0.3, output[2].accuracy, Tol);
        }

        [Test]
        public void RecentSeries_Accuracy_MatchesResultAccuracy()
        {
            // 锚点 13：accuracy 逐字等于 result.Accuracy（容差 1e-9）
            var data = Hist(Rec(accuracy: 0.123456789), Rec(accuracy: 0.987654321));
            var output = new HistoryPoint[2];
            Assert.AreEqual(2, HistoryAnalysis.RecentSeries(data, 2, output));
            Assert.AreEqual(0.123456789, output[0].accuracy, Tol);
            Assert.AreEqual(0.987654321, output[1].accuracy, Tol);
        }

        [Test]
        public void RecentSeries_ModeCaseMismatch_NotFinder()
        {
            // ordinal 精确比较："Quick" != "quick"，按非查找局取 played 且区间归零
            var rec = new SessionRecord
            {
                mode = "Quick",
                playedCmPer360 = 30.0,
                centerCmPer360 = 48.0,
                lowCmPer360 = 44.0,
                highCmPer360 = 52.0,
            };
            var output = new HistoryPoint[1];
            Assert.AreEqual(1, HistoryAnalysis.RecentSeries(Hist(rec), 1, output));
            Assert.IsFalse(output[0].isFinder);
            Assert.AreEqual(30.0, output[0].cmPer360, Tol);
            Assert.AreEqual(0.0, output[0].lowCmPer360, Tol);
            Assert.AreEqual(0.0, output[0].highCmPer360, Tol);
        }

        [Test]
        public void RecentSeries_AnyInput_DoesNotMutateHistory()
        {
            // 只读性：调用前后列表与记录字段不变
            var data = Hist(
                Rec(mode: "quick", accuracy: 0.5, center: 48.0, low: 44.4, high: 51.6),
                Rec(mode: "training", accuracy: 0.7));
            int countBefore = data.sessions.Count;
            var first = data.sessions[0];
            var second = data.sessions[1];

            var output = new HistoryPoint[5];
            HistoryAnalysis.RecentSeries(data, 5, output);

            Assert.AreEqual(countBefore, data.sessions.Count);
            Assert.AreSame(first, data.sessions[0]);
            Assert.AreSame(second, data.sessions[1]);
            Assert.AreEqual(48.0, first.centerCmPer360, Tol);
            Assert.AreEqual(0.7, second.result.Accuracy, Tol);
        }
    }
}