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
    }
}