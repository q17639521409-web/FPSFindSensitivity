using FPSFind.Pure;
using NUnit.Framework;

namespace FPSFind.Tests.EditMode
{
    public class FinderPromptsTests
    {
        // 锚点 1：首轮低档完成 → 标题预告切高档（逐字精确）
        [Test]
        public void WaitingTitle_FirstRoundNextHigh_ShowsSwitchTitle()
        {
            Assert.AreEqual("第 1/3 轮 · 低档完成，切换高档", FinderPrompts.WaitingTitle(0, 3, true));
        }

        // 锚点 2：第三轮（共 7 轮）低档完成 → roundIndex+1 显示为 3
        [Test]
        public void WaitingTitle_ThirdOfSevenNextHigh_ShowsSwitchTitle()
        {
            Assert.AreEqual("第 3/7 轮 · 低档完成，切换高档", FinderPrompts.WaitingTitle(2, 7, true));
        }

        // 锚点 3：选档后准备下一轮 → 标题为准备开始
        [Test]
        public void WaitingTitle_SecondRoundNotHigh_ShowsPrepareTitle()
        {
            Assert.AreEqual("第 2/3 轮 · 准备开始", FinderPrompts.WaitingTitle(1, 3, false));
        }

        // 锚点 4：末轮（7/7）选档后 → 准备开始
        [Test]
        public void WaitingTitle_LastRoundNotHigh_ShowsPrepareTitle()
        {
            Assert.AreEqual("第 7/7 轮 · 准备开始", FinderPrompts.WaitingTitle(6, 7, false));
        }

        // 锚点 5：单轮模式（1/1）→ 准备开始
        [Test]
        public void WaitingTitle_SingleRoundNotHigh_ShowsPrepareTitle()
        {
            Assert.AreEqual("第 1/1 轮 · 准备开始", FinderPrompts.WaitingTitle(0, 1, false));
        }

        // 锚点 6：高档整数灵敏度 → F1 一位小数（逐字精确）
        [Test]
        public void NextRoundLine_HighIntegerValue_ShowsOneDecimal()
        {
            Assert.AreEqual("下一轮灵敏度：高档 48.0 cm/360", FinderPrompts.NextRoundLine(48.0f, true));
        }

        // 锚点 7：低档带小数 → 保留一位小数
        [Test]
        public void NextRoundLine_LowFractionalValue_ShowsOneDecimal()
        {
            Assert.AreEqual("下一轮灵敏度：低档 36.5 cm/360", FinderPrompts.NextRoundLine(36.5f, false));
        }

        // 锚点 8：高档另一整数值 → 55.0
        [Test]
        public void NextRoundLine_HighAnotherInteger_ShowsOneDecimal()
        {
            Assert.AreEqual("下一轮灵敏度：高档 55.0 cm/360", FinderPrompts.NextRoundLine(55.0f, true));
        }

        // 锚点 9：低档 CS2 基准附近值 → 51.9
        [Test]
        public void NextRoundLine_LowNearCsBaseline_ShowsOneDecimal()
        {
            Assert.AreEqual("下一轮灵敏度：低档 51.9 cm/360", FinderPrompts.NextRoundLine(51.9f, false));
        }

        // 锚点 10：继续提示为固定常量（UI 逐帧引用零分配）
        [Test]
        public void ContinueHint_Always_FixedText()
        {
            Assert.AreEqual("点击鼠标继续", FinderPrompts.ContinueHint);
        }

        // 补充边界：单轮模式（roundCount=1）的 high 分支
        [Test]
        public void WaitingTitle_SingleRoundNextHigh_ShowsSwitchTitle()
        {
            Assert.AreEqual("第 1/1 轮 · 低档完成，切换高档", FinderPrompts.WaitingTitle(0, 1, true));
        }

        // 补充边界：F1 四舍五入到一位小数（51.95 → 51.9 或 52.0 取决于浮点表示，用同式比较避免歧义）
        [Test]
        public void NextRoundLine_RoundingValue_MatchesF1Format()
        {
            const float v = 51.95f;
            Assert.AreEqual($"下一轮灵敏度：高档 {v:F1} cm/360", FinderPrompts.NextRoundLine(v, true));
        }

        // ===== M2-01d3 新增：四态文案 / 指标值 / 差值文案 / CompareDiffs 归一化 =====

        // 锚点 1：第 2/7 轮高档横幅（逐字精确）
        [Test]
        public void TestingBanner_SecondOfSevenHigh_ShowsBanner()
        {
            Assert.AreEqual("灵敏度查找 · 第2/7轮 · 正在测试高档 55.8 cm/360", FinderPrompts.TestingBanner(1, 7, true, 55.8f));
        }

        // 锚点 2：第 1/3 轮低档横幅（逐字精确）
        [Test]
        public void TestingBanner_FirstOfThreeLow_ShowsBanner()
        {
            Assert.AreEqual("灵敏度查找 · 第1/3轮 · 正在测试低档 48.2 cm/360", FinderPrompts.TestingBanner(0, 3, false, 48.2f));
        }

        // 锚点 3：Compare 标题（逐字精确）
        [Test]
        public void CompareTitle_FirstOfThree_ShowsTitle()
        {
            Assert.AreEqual("第 1/3 轮对比 · 选更好的一档", FinderPrompts.CompareTitle(0, 3));
        }

        // 锚点 4：档位面板头低/高两分支（逐字精确）
        [Test]
        public void TierHeader_LowAndHigh_ShowsHeaders()
        {
            Assert.AreEqual("低档 46.2 cm/360", FinderPrompts.TierHeader(false, 46.2f));
            Assert.AreEqual("高档 53.8 cm/360", FinderPrompts.TierHeader(true, 53.8f));
        }

        // 锚点 5：Done 区间行（逐字精确）
        [Test]
        public void DoneRange_QuickInterval_ShowsRange()
        {
            Assert.AreEqual("44.4 ~ 51.6 cm/360", FinderPrompts.DoneRange(44.4f, 51.6f));
        }

        // 锚点 6：Done 中心提示（逐字精确）
        [Test]
        public void DoneCenter_IntegerCenter_ShowsHint()
        {
            Assert.AreEqual("中心 48.0 cm/360 · 在区间内按手感微调", FinderPrompts.DoneCenter(48.0f));
        }

        // 锚点 7：CS2 换算锚点（800 DPI × 51.95 cm/360 ≈ 1.000）
        [Test]
        public void GameSensitivityText_Cs2Anchor_ShowsConversion()
        {
            Assert.AreEqual("CS2 ≈ 1.000", FinderPrompts.GameSensitivityText("cs2", 800f, 51.95f));
        }

        // 锚点 8：Valorant 换算锚点（800 DPI × 46.66 cm/360 ≈ 0.350）
        [Test]
        public void GameSensitivityText_ValorantAnchor_ShowsConversion()
        {
            Assert.AreEqual("Valorant ≈ 0.350", FinderPrompts.GameSensitivityText("valorant", 800f, 46.66f));
        }

        // 锚点 9：不支持的游戏 → 占位破折号，不抛异常
        [Test]
        public void GameSensitivityText_Unsupported_ShowsDash()
        {
            string text = null;
            Assert.DoesNotThrow(() => text = FinderPrompts.GameSensitivityText("apex", 800f, 50f));
            Assert.AreEqual("apex ≈ —", text);
        }

        // 锚点 10a：暂停面板档位说明两分支（逐字精确）
        [Test]
        public void WaitingCaption_BothPhases_ShowsCaption()
        {
            Assert.AreEqual("下一轮 · 高档", FinderPrompts.WaitingCaption(true));
            Assert.AreEqual("下一轮 · 低档", FinderPrompts.WaitingCaption(false));
        }

        // 锚点 10b：暂停面板基线行（逐字精确）
        [Test]
        public void WaitingBaseline_Value_ShowsOneDecimal()
        {
            Assert.AreEqual("基线 51.9 cm/360", FinderPrompts.WaitingBaseline(51.9f));
        }

        // 锚点 11a：得分 F0（SessionResult.Score 为 int，取 124 验证 F0 输出）
        [Test]
        public void MetricValue_Score_ShowsF0()
        {
            var r = new SessionResult { Score = 124 };
            Assert.AreEqual("124", FinderPrompts.MetricValue(r, 0));
        }

        // 锚点 11b：平均到位 F0 + " ms"（450.4 → 450 ms）
        [Test]
        public void MetricValue_AvgTime_ShowsMs()
        {
            var r = new SessionResult { AvgTimeToHitMs = 450.4 };
            Assert.AreEqual("450 ms", FinderPrompts.MetricValue(r, 2));
        }

        // 锚点 11c：命中率百分比用与产物相同的 ToString("P0") 表达式构建期望值（避免 culture 差异）
        [Test]
        public void MetricValue_Accuracy_UsesP0Expression()
        {
            var r = new SessionResult { Accuracy = 0.8 };
            Assert.AreEqual(r.Accuracy.ToString("P0"), FinderPrompts.MetricValue(r, 1));
        }

        // 锚点 11d：index 越界（5 / -1）→ 占位破折号
        [Test]
        public void MetricValue_IndexOutOfRange_ShowsDash()
        {
            var r = new SessionResult { Score = 100 };
            Assert.AreEqual("—", FinderPrompts.MetricValue(r, 5));
            Assert.AreEqual("—", FinderPrompts.MetricValue(r, -1));
        }

        // 锚点 12：五指标归一化差值（方向/分母；浮点容差 1e-6）
        [Test]
        public void CompareDiffs_MixedResults_NormalizesWithDirection()
        {
            var low = new SessionResult { Score = 100, Accuracy = 0.8, AvgTimeToHitMs = 500, OvershootRate = 0.3, UndershootRate = 0.1 };
            var high = new SessionResult { Score = 120, Accuracy = 0.6, AvgTimeToHitMs = 400, OvershootRate = 0.1, UndershootRate = 0.3 };
            var output = new float[5];
            FinderPrompts.CompareDiffs(low, high, output);
            Assert.AreEqual(20.0 / 120.0, output[0], 1e-6); // 得分 high-low，分母 max(100,120)
            Assert.AreEqual(-0.25, output[1], 1e-6);        // 命中率 high-low，分母 0.8
            Assert.AreEqual(0.2, output[2], 1e-6);          // 到位时间 low-high（越低越好），分母 500
            Assert.AreEqual(0.2 / 0.3, output[3], 1e-6);    // 过冲 low-high，分母 0.3
            Assert.AreEqual(-0.2 / 0.3, output[4], 1e-6);   // 欠冲 low-high，分母 0.3
        }

        // 锚点 13a：全零输入 → 全 0（denom<=0 守卫；预填哨兵值确认被覆写）
        [Test]
        public void CompareDiffs_AllZero_OutputsZero()
        {
            var output = new float[] { 1f, 1f, 1f, 1f, 1f };
            FinderPrompts.CompareDiffs(default(SessionResult), default(SessionResult), output);
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(0f, output[i], 1e-6);
            }
        }

        // 锚点 13b：output null / 长度 4 → 直接 return，不抛异常
        [Test]
        public void CompareDiffs_NullOrShortOutput_NoThrow()
        {
            var low = new SessionResult { Score = 100 };
            var high = new SessionResult { Score = 120 };
            Assert.DoesNotThrow(() => FinderPrompts.CompareDiffs(low, high, null));
            var shortOutput = new float[4];
            Assert.DoesNotThrow(() => FinderPrompts.CompareDiffs(low, high, shortOutput));
        }

        // 锚点 14a：差值绝对值文案（得分 "20"、到位时间 "100 ms"）
        [Test]
        public void CompareDiffText_ScoreAndTime_ShowsAbsDiff()
        {
            var low = new SessionResult { Score = 100, AvgTimeToHitMs = 500 };
            var high = new SessionResult { Score = 120, AvgTimeToHitMs = 400 };
            Assert.AreEqual("20", FinderPrompts.CompareDiffText(low, high, 0));
            Assert.AreEqual("100 ms", FinderPrompts.CompareDiffText(low, high, 2));
        }

        // 锚点 14b：相等输入 → 五指标全 "0"
        [Test]
        public void CompareDiffText_EqualResults_ShowsZero()
        {
            var r = new SessionResult { Score = 100, Accuracy = 0.8, AvgTimeToHitMs = 500, OvershootRate = 0.3, UndershootRate = 0.1 };
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual("0", FinderPrompts.CompareDiffText(r, r, i));
            }
        }

        // 锚点 14c：index 越界（5 / -1）→ 占位破折号
        [Test]
        public void CompareDiffText_IndexOutOfRange_ShowsDash()
        {
            var r = new SessionResult { Score = 100 };
            Assert.AreEqual("—", FinderPrompts.CompareDiffText(r, r, 5));
            Assert.AreEqual("—", FinderPrompts.CompareDiffText(r, r, -1));
        }

        // 锚点 14d：差值百分比用与产物相同的 ToString("P0") 表达式构建期望值（避免 culture 差异）
        [Test]
        public void CompareDiffText_Accuracy_UsesP0Expression()
        {
            var low = new SessionResult { Accuracy = 0.8, OvershootRate = 0.3, UndershootRate = 0.1 };
            var high = new SessionResult { Accuracy = 0.6, OvershootRate = 0.1, UndershootRate = 0.3 };
            Assert.AreEqual(System.Math.Abs(high.Accuracy - low.Accuracy).ToString("P0"), FinderPrompts.CompareDiffText(low, high, 1));
            Assert.AreEqual(System.Math.Abs(high.OvershootRate - low.OvershootRate).ToString("P0"), FinderPrompts.CompareDiffText(low, high, 3));
            Assert.AreEqual(System.Math.Abs(high.UndershootRate - low.UndershootRate).ToString("P0"), FinderPrompts.CompareDiffText(low, high, 4));
        }

        // 锚点 15：五指标标签长度与逐字、CompareHint 逐字
        [Test]
        public void MetricLabels_And_CompareHint_Verbatim()
        {
            Assert.AreEqual(5, FinderPrompts.MetricLabels.Length);
            Assert.AreEqual("得分", FinderPrompts.MetricLabels[0]);
            Assert.AreEqual("命中率", FinderPrompts.MetricLabels[1]);
            Assert.AreEqual("平均到位", FinderPrompts.MetricLabels[2]);
            Assert.AreEqual("过冲", FinderPrompts.MetricLabels[3]);
            Assert.AreEqual("欠冲", FinderPrompts.MetricLabels[4]);
            Assert.AreEqual("凭手感为主，数据为辅：哪一档打得更舒服？", FinderPrompts.CompareHint);
        }
    }
}