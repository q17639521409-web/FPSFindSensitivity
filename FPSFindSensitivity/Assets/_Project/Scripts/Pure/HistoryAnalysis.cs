using System;

namespace FPSFind.Pure
{
    /// <summary>历史统计纯逻辑（只读、null 安全；记录列表头部最旧、尾部最新，见 HistoryOps.Append）。</summary>
    public static class HistoryAnalysis
    {
        /// <summary>从尾部向前扫描，返回第一条 chosenCmPer360 &gt; 0 记录的该值；没有则 0。</summary>
        public static double LatestChosenCmPer360(HistoryData data)
        {
            if (data == null || data.sessions == null) return 0.0;
            var sessions = data.sessions;
            for (int i = sessions.Count - 1; i >= 0; i--)
            {
                var record = sessions[i];
                if (record != null && record.chosenCmPer360 > 0.0) return record.chosenCmPer360;
            }
            return 0.0;
        }

        /// <summary>记录总数；空历史 0。</summary>
        public static int CountSessions(HistoryData data)
        {
            if (data == null || data.sessions == null) return 0;
            return data.sessions.Count;
        }

        /// <summary>按模式精确匹配（ordinal）计数；data 或 mode 为 null 返回 0。</summary>
        public static int CountByMode(HistoryData data, string mode)
        {
            if (data == null || data.sessions == null || mode == null) return 0;
            var sessions = data.sessions;
            int count = 0;
            for (int i = 0; i < sessions.Count; i++)
            {
                var record = sessions[i];
                if (record != null && string.Equals(record.mode, mode, StringComparison.Ordinal)) count++;
            }
            return count;
        }

        /// <summary>从尾部向前找第一条 (quick 或 normal) 且 low/high 均 &gt; 0 的记录；找到输出其 center/low/high 并返回 true，否则三 out 全 0 返回 false。</summary>
        public static bool LatestFinderInterval(HistoryData data, out double center, out double low, out double high)
        {
            center = 0.0;
            low = 0.0;
            high = 0.0;
            if (data == null || data.sessions == null) return false;
            var sessions = data.sessions;
            for (int i = sessions.Count - 1; i >= 0; i--)
            {
                var record = sessions[i];
                if (record == null) continue;
                // C# 字符串 == 即 ordinal 精确比较，且无分配
                bool isFinderMode = record.mode == "quick" || record.mode == "normal";
                if (isFinderMode && record.lowCmPer360 > 0.0 && record.highCmPer360 > 0.0)
                {
                    center = record.centerCmPer360;
                    low = record.lowCmPer360;
                    high = record.highCmPer360;
                    return true;
                }
            }
            return false;
        }

        /// <summary>取尾部 min(lastN, Count) 条记录 result.Accuracy 的算术平均；空历史 0；lastN &lt; 1 抛 ArgumentOutOfRangeException。</summary>
        public static double AverageAccuracy(HistoryData data, int lastN)
        {
            if (lastN < 1) throw new ArgumentOutOfRangeException(nameof(lastN), "lastN 必须 >= 1");
            if (data == null || data.sessions == null) return 0.0;
            var sessions = data.sessions;
            int count = sessions.Count;
            if (count == 0) return 0.0;
            int take = lastN < count ? lastN : count;
            double sum = 0.0;
            for (int i = count - take; i < count; i++)
            {
                var record = sessions[i];
                sum += record != null ? record.result.Accuracy : 0.0;
            }
            return sum / take;
        }

        /// <summary>全部记录 result.Score 的最大值；空历史 0。</summary>
        public static int BestScore(HistoryData data)
        {
            if (data == null || data.sessions == null) return 0;
            var sessions = data.sessions;
            int best = 0;
            bool any = false;
            for (int i = 0; i < sessions.Count; i++)
            {
                var record = sessions[i];
                if (record == null) continue;
                int score = record.result.Score;
                if (!any || score > best)
                {
                    best = score;
                    any = true;
                }
            }
            return best;
        }

        /// <summary>按距尾部的偏移取记录（indexFromEnd=0 为最新一条）；越界（含负数）或空历史返回 null。</summary>
        public static SessionRecord GetRecent(HistoryData data, int indexFromEnd)
        {
            if (data == null || data.sessions == null || indexFromEnd < 0) return null;
            var sessions = data.sessions;
            int index = sessions.Count - 1 - indexFromEnd;
            if (index < 0) return null;
            return sessions[index];
        }

        /// <summary>取尾部最近 n 条有效记录（跳过 null），按最旧→最新写入 output，返回写入数。
        /// data/sessions/output 为 null 或 n&lt;1 返回 0；take = min(n, sessions.Count, output.Length)。</summary>
        public static int RecentSeries(HistoryData data, int n, HistoryPoint[] output)
        {
            if (data == null || data.sessions == null || output == null || n < 1) return 0;
            var sessions = data.sessions;
            int take = n;
            if (take > sessions.Count) take = sessions.Count;
            if (take > output.Length) take = output.Length;

            int written = 0;
            for (int i = sessions.Count - take; i < sessions.Count; i++)
            {
                var record = sessions[i];
                if (record == null) continue;
                // C# 字符串 == 即 ordinal 精确比较，且无分配
                bool isFinder = record.mode == "quick" || record.mode == "normal";
                output[written] = new HistoryPoint
                {
                    cmPer360 = isFinder ? record.centerCmPer360 : record.playedCmPer360,
                    lowCmPer360 = isFinder ? record.lowCmPer360 : 0.0,
                    highCmPer360 = isFinder ? record.highCmPer360 : 0.0,
                    accuracy = record.result.Accuracy,
                    isFinder = isFinder,
                };
                written++;
            }
            return written;
        }
    }

    /// <summary>历史曲线单点（RecentSeries 输出；训练局 low/high 为 0）。</summary>
    public struct HistoryPoint
    {
        /// <summary>查找局=centerCmPer360；训练局=playedCmPer360（0=未知）。</summary>
        public double cmPer360;
        /// <summary>查找局区间下限；训练局 0。</summary>
        public double lowCmPer360;
        /// <summary>查找局区间上限；训练局 0。</summary>
        public double highCmPer360;
        /// <summary>本局命中率（result.Accuracy）。</summary>
        public double accuracy;
        /// <summary>是否查找局（mode 为 quick 或 normal，ordinal 比较）。</summary>
        public bool isFinder;
    }
}