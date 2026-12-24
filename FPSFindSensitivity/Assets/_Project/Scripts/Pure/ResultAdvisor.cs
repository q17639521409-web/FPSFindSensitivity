namespace FPSFind.Pure
{
    /// <summary>结算页分块文案（纯字符串 POCO）。</summary>
    public struct AdviceBlocks
    {
        public string ScoreText;      // 得分/命中率块
        public string SpeedText;      // 到位速度块
        public string OvershootText;  // 过冲分析块
        public string UndershootText; // 欠冲分析块
        public string OffsetText;     // 落点精度块
        public string Suggestion;     // 综合建议块
    }

    /// <summary>由结算数据生成分块解读与建议。仅在会话结束调用一次（允许字符串分配，非热路径）。</summary>
    public static class ResultAdvisor
    {
        /// <summary>过冲/欠冲警戒线。</summary>
        public const double WarnRate = 0.25;

        /// <summary>落点偏边缘警戒线。</summary>
        public const double OffsetWarn = 0.6;

        /// <summary>按 M1-06 文案规则生成六块解读与综合建议。</summary>
        public static AdviceBlocks Build(SessionResult r)
        {
            // 未射击时无任何指标可解读，直接短路返回
            if (r.Shots == 0)
            {
                return new AdviceBlocks
                {
                    ScoreText = "本局未射击",
                    SpeedText = "无数据",
                    OvershootText = "无数据",
                    UndershootText = "无数据",
                    OffsetText = "无数据",
                    Suggestion = "本局没有射击记录，先打一局再看分析"
                };
            }

            var blocks = new AdviceBlocks
            {
                ScoreText = $"得分 {r.Score}｜命中率 {r.Accuracy:P0}（{r.Hits}/{r.Shots}）",
                SpeedText = $"平均到位 {r.AvgTimeToHitMs:F0} ms" +
                    (r.AvgTimeToHitMs < 400 ? "——出手很快" : "——可以练预判与启动速度"),
                OvershootText = $"过冲率 {r.OvershootRate:P0}" +
                    (r.OvershootRate >= WarnRate ? "——甩枪经常过头再回拉，灵敏度可能偏高" : "——甩枪幅度控制好，不过头"),
                UndershootText = $"欠冲率 {r.UndershootRate:P0}" +
                    (r.UndershootRate >= WarnRate ? "——经常停不到位再补枪，灵敏度可能偏低" : "——到位干脆，无明显补枪"),
                OffsetText = $"平均落点 {r.MeanHitOffset:F2}（0=靶心 1=擦边）" +
                    (r.MeanHitOffset > OffsetWarn ? "——命中偏边缘，瞄准精度有待提高" : "——命中靠近靶心")
            };

            if (r.ExpiredTargets > 0)
            {
                blocks.ScoreText += $"｜过期靶 {r.ExpiredTargets}";
            }

            // 四分支按序判断：单一问题给方向建议，双高先练稳定，双低保持
            if (r.OvershootRate >= WarnRate && r.UndershootRate < WarnRate)
            {
                blocks.Suggestion = "建议：尝试更低的灵敏度（区间偏低端），减少甩过头";
            }
            else if (r.UndershootRate >= WarnRate && r.OvershootRate < WarnRate)
            {
                blocks.Suggestion = "建议：尝试更高的灵敏度（区间偏高端），减少补枪";
            }
            else if (r.OvershootRate >= WarnRate && r.UndershootRate >= WarnRate)
            {
                blocks.Suggestion = "建议：过冲欠冲都多，先固定一个灵敏度练动作稳定性";
            }
            else
            {
                blocks.Suggestion = "建议：甩枪质量不错，保持当前灵敏度继续巩固";
            }

            return blocks;
        }
    }
}