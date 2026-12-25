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

        /// <summary>Compare 提示（常量）。</summary>
        public const string CompareHint = "凭手感为主，数据为辅：哪一档打得更舒服？";

        /// <summary>五指标标签（序：得分/命中率/平均到位/过冲/欠冲）。</summary>
        public static readonly string[] MetricLabels = { "得分", "命中率", "平均到位", "过冲", "欠冲" };

        /// <summary>Testing 横幅（与现版文案逐字一致）。</summary>
        public static string TestingBanner(int roundIndex, int roundCount, bool highPhase, float cmPer360)
        {
            return $"灵敏度查找 · 第{roundIndex + 1}/{roundCount}轮 · 正在测试{(highPhase ? "高档" : "低档")} {cmPer360:F1} cm/360";
        }

        /// <summary>Compare 标题（与现版逐字一致）。</summary>
        public static string CompareTitle(int roundIndex, int roundCount)
        {
            return $"第 {roundIndex + 1}/{roundCount} 轮对比 · 选更好的一档";
        }

        /// <summary>档位面板头。</summary>
        public static string TierHeader(bool isHigh, float cmPer360)
        {
            return $"{(isHigh ? "高档" : "低档")} {cmPer360:F1} cm/360";
        }

        /// <summary>Done 区间行。</summary>
        public static string DoneRange(float low, float high)
        {
            return $"{low:F1} ~ {high:F1} cm/360";
        }

        /// <summary>Done 中心提示。</summary>
        public static string DoneCenter(float center)
        {
            return $"中心 {center:F1} cm/360 · 在区间内按手感微调";
        }

        /// <summary>游戏换算行。game 显示名：cs2→CS2、valorant→Valorant、其余原样。
        /// 不支持的游戏（GameProfiles.IsSupported=false）→ "{显示名} ≈ —"，不抛异常。</summary>
        public static string GameSensitivityText(string game, float dpi, float center)
        {
            string display = GameDisplayName(game);
            if (!GameProfiles.IsSupported(game)) return $"{display} ≈ —";
            return $"{display} ≈ {GameProfiles.ToGameSensitivity(game, dpi, center):F3}";
        }

        /// <summary>暂停面板档位说明。</summary>
        public static string WaitingCaption(bool isHigh)
        {
            return isHigh ? "下一轮 · 高档" : "下一轮 · 低档";
        }

        /// <summary>暂停面板基线行。</summary>
        public static string WaitingBaseline(float baseCm)
        {
            return $"基线 {baseCm:F1} cm/360";
        }

        /// <summary>单指标值文案（序同 MetricLabels）。index 越界 → "—"。
        /// 0: Score F0；1: Accuracy P0；2: AvgTimeToHitMs F0 + " ms"；3: OvershootRate P0；4: UndershootRate P0。</summary>
        public static string MetricValue(SessionResult r, int index)
        {
            switch (index)
            {
                case 0: return r.Score.ToString("F0");
                case 1: return r.Accuracy.ToString("P0");
                case 2: return r.AvgTimeToHitMs.ToString("F0") + " ms";
                case 3: return r.OvershootRate.ToString("P0");
                case 4: return r.UndershootRate.ToString("P0");
                default: return "—";
            }
        }

        /// <summary>差值绝对值文案（单位同 MetricValue；差为 0 → "0"；index 越界 → "—"）。</summary>
        public static string CompareDiffText(SessionResult low, SessionResult high, int index)
        {
            double diff;
            switch (index)
            {
                case 0: diff = System.Math.Abs((double)high.Score - low.Score); break;
                case 1: diff = System.Math.Abs(high.Accuracy - low.Accuracy); break;
                case 2: diff = System.Math.Abs(high.AvgTimeToHitMs - low.AvgTimeToHitMs); break;
                case 3: diff = System.Math.Abs(high.OvershootRate - low.OvershootRate); break;
                case 4: diff = System.Math.Abs(high.UndershootRate - low.UndershootRate); break;
                default: return "—";
            }
            if (diff == 0.0) return "0";
            switch (index)
            {
                case 0: return diff.ToString("F0");
                case 2: return diff.ToString("F0") + " ms";
                default: return diff.ToString("P0");
            }
        }

        /// <summary>五指标归一化差值填充 output[0..4]，clamp [-1,1]，正=高档更优。
        /// output null/长度&lt;5 → return。方向：得分/命中率 = high-low；到位时间/过冲/欠冲 = low-high（越低越好）。
        /// denom = max(|low值|, |high值|)；denom&lt;=0 或 raw/denom 为 NaN → 0。</summary>
        public static void CompareDiffs(SessionResult low, SessionResult high, float[] output)
        {
            if (output == null || output.Length < 5) return;
            output[0] = NormalizedDiff((double)high.Score - low.Score, low.Score, high.Score);
            output[1] = NormalizedDiff(high.Accuracy - low.Accuracy, low.Accuracy, high.Accuracy);
            output[2] = NormalizedDiff(low.AvgTimeToHitMs - high.AvgTimeToHitMs, low.AvgTimeToHitMs, high.AvgTimeToHitMs);
            output[3] = NormalizedDiff(low.OvershootRate - high.OvershootRate, low.OvershootRate, high.OvershootRate);
            output[4] = NormalizedDiff(low.UndershootRate - high.UndershootRate, low.UndershootRate, high.UndershootRate);
        }

        // 归一化：denom<=0 或 NaN → 0；clamp [-1,1]（Infinity 一并被 clamp 收拢）
        private static float NormalizedDiff(double raw, double lowValue, double highValue)
        {
            double denom = System.Math.Max(System.Math.Abs(lowValue), System.Math.Abs(highValue));
            if (denom <= 0.0) return 0f;
            double t = raw / denom;
            if (double.IsNaN(t)) return 0f;
            if (t > 1.0) t = 1.0;
            else if (t < -1.0) t = -1.0;
            return (float)t;
        }

        // 显示名匹配与 IsSupported 同口径（忽略大小写与首尾空白）；其余原样返回
        private static string GameDisplayName(string game)
        {
            string id = string.IsNullOrWhiteSpace(game) ? null : game.Trim().ToLowerInvariant();
            if (id == "cs2") return "CS2";
            if (id == "valorant") return "Valorant";
            return game;
        }
    }
}