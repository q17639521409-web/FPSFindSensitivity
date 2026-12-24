namespace FPSFind.Pure
{
    /// <summary>查找流程切换暂停文案（M1-13）：进入 WaitingContinue 时构建一次，UI 逐帧只画缓存。</summary>
    public static class FinderPrompts
    {
        /// <summary>继续提示（常量，UI 逐帧直接引用，零分配）。</summary>
        public const string ContinueHint = "点击鼠标继续";

        /// <summary>暂停标题。nextIsHigh=true：低档轮完成即将切高档（同轮内）；false：选档后准备下一轮。</summary>
        public static string WaitingTitle(int roundIndex, int roundCount, bool nextIsHigh)
        {
            // 仅状态切换时调用一次（非热路径，允许字符串分配）；下标合法性由调用方保证
            return nextIsHigh
                ? $"第 {roundIndex + 1}/{roundCount} 轮 · 低档完成，切换高档"
                : $"第 {roundIndex + 1}/{roundCount} 轮 · 准备开始";
        }

        /// <summary>下一轮灵敏度预告行（cm/360 保留一位小数）。</summary>
        public static string NextRoundLine(float cmPer360, bool isHigh)
        {
            return $"下一轮灵敏度：{(isHigh ? "高档" : "低档")} {cmPer360:F1} cm/360";
        }
    }
}