namespace FPSFind.Pure
{
    /// <summary>单个指标面板文案：标题 + 大号数值 + 一行解读。</summary>
    public struct MetricPanel
    {
        public string Title;
        public string Value;
        public string Hint;
    }

    /// <summary>整轮结算的六个指标面板（3×2 网格数据源）。</summary>
    public struct RoundPanelSet
    {
        public MetricPanel Score;      // 得分
        public MetricPanel Accuracy;   // 命中率
        public MetricPanel Speed;      // 平均到位
        public MetricPanel Overshoot;  // 过冲
        public MetricPanel Undershoot; // 欠冲
        public MetricPanel Offset;     // 落点
    }

    /// <summary>由结算数据生成六面板文案。仅轮末调用一次（允许字符串分配，非热路径）。</summary>
    public static class ResultPanels
    {
        // 阈值与 ResultAdvisor 保持一致
        private const double WarnRate = 0.25;
        private const double OffsetWarn = 0.6;
        private const double FastHitMs = 400;

        /// <summary>按 M1-11 文案规则生成六面板（Title 固定；Value 格式化；Hint 按阈值分支）。</summary>
        public static RoundPanelSet Build(SessionResult r)
        {
            return new RoundPanelSet
            {
                Score = new MetricPanel
                {
                    Title = "得分",
                    Value = r.Score.ToString("F0"),
                    Hint = r.Shots == 0 ? "没有射击记录" : "命中越多、越快，得分越高"
                },
                Accuracy = new MetricPanel
                {
                    Title = "命中率",
                    Value = r.Accuracy.ToString("P0"),
                    Hint = r.Shots == 0 ? "—"
                        : r.Accuracy < 0.5 ? "空枪偏多，先求稳再求快"
                        : "保持住"
                },
                Speed = new MetricPanel
                {
                    Title = "平均到位",
                    Value = r.AvgTimeToHitMs.ToString("F0") + " ms",
                    Hint = r.Hits == 0 ? "—"
                        : r.AvgTimeToHitMs < FastHitMs ? "出手很快"
                        : "练启动速度"
                },
                Overshoot = new MetricPanel
                {
                    Title = "过冲率",
                    Value = r.OvershootRate.ToString("P0"),
                    Hint = r.OvershootRate > WarnRate ? "甩过头偏多，试更低灵敏度" : "控制良好"
                },
                Undershoot = new MetricPanel
                {
                    Title = "欠冲率",
                    Value = r.UndershootRate.ToString("P0"),
                    Hint = r.UndershootRate > WarnRate ? "停不到位偏多，试更高灵敏度" : "控制良好"
                },
                Offset = new MetricPanel
                {
                    Title = "平均落点",
                    Value = r.MeanHitOffset.ToString("F2"),
                    Hint = r.Hits == 0 ? "—"
                        : r.MeanHitOffset > OffsetWarn ? "落点偏散，贴靶心再快"
                        : "落点集中"
                }
            };
        }
    }
}