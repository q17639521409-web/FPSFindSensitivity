using System;
using System.Text;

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
        public string SegmentText;    // 分项目成绩块（仅 BuildRound 填充）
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
                    Suggestion = "本局没有射击记录，先打一局再看分析",
                    SegmentText = string.Empty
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
                    (r.MeanHitOffset > OffsetWarn ? "——命中偏边缘，瞄准精度有待提高" : "——命中靠近靶心"),
                SegmentText = string.Empty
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

        /// <summary>整轮结算：总体六块 + 分项目成绩行。names 为 null 时用"项目{i+1}"兜底。</summary>
        public static AdviceBlocks BuildRound(SessionResult overall, SessionResult[] segments, int count, string[] names)
        {
            if (segments == null) throw new ArgumentNullException(nameof(segments));
            if (count <= 0 || count > segments.Length) throw new ArgumentOutOfRangeException(nameof(count));

            var blocks = Build(overall);

            // 仅轮末调用一次，允许字符串分配
            var sb = new StringBuilder("分项成绩：");
            for (int i = 0; i < count; i++)
            {
                if (i > 0) sb.Append('｜');
                // names 为 null、长度不足或条目为空时按"项目{i+1}"兜底
                string name = names != null && i < names.Length && !string.IsNullOrEmpty(names[i])
                    ? names[i]
                    : $"项目{i + 1}";
                var s = segments[i];
                sb.Append($"{name} 得分{s.Score}（命中率{s.Accuracy:P0}）");
            }
            blocks.SegmentText = sb.ToString();
            return blocks;
        }
    }
}