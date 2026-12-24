using System;

namespace FPSFind.Pure
{
    /// <summary>把分段结算加权聚合为整轮结算。仅在轮末调用一次（非热路径）。</summary>
    public static class RoundAggregator
    {
        /// <summary>计数求和；到位时间按 Hits 加权，三比率按 EngagementCount 加权；分母为 0 时取 0。</summary>
        public static SessionResult Aggregate(SessionResult[] segments, int count)
        {
            if (segments == null) throw new ArgumentNullException(nameof(segments));
            if (count <= 0 || count > segments.Length) throw new ArgumentOutOfRangeException(nameof(count));

            int shots = 0, hits = 0, score = 0, expired = 0, engagements = 0;
            float duration = 0f;
            double timeWeightedSum = 0.0;
            double overshootWeightedSum = 0.0;
            double undershootWeightedSum = 0.0;
            double offsetWeightedSum = 0.0;

            for (int i = 0; i < count; i++)
            {
                var s = segments[i];
                shots += s.Shots;
                hits += s.Hits;
                score += s.Score;
                expired += s.ExpiredTargets;
                engagements += s.EngagementCount;
                duration += s.DurationSeconds;
                timeWeightedSum += s.AvgTimeToHitMs * s.Hits;
                overshootWeightedSum += s.OvershootRate * s.EngagementCount;
                undershootWeightedSum += s.UndershootRate * s.EngagementCount;
                offsetWeightedSum += s.MeanHitOffset * s.EngagementCount;
            }

            return new SessionResult
            {
                Shots = shots,
                Hits = hits,
                Accuracy = TaskScoring.Accuracy(shots, hits),
                Score = score,
                AvgTimeToHitMs = hits > 0 ? timeWeightedSum / hits : 0.0,
                DurationSeconds = duration,
                OvershootRate = engagements > 0 ? overshootWeightedSum / engagements : 0.0,
                UndershootRate = engagements > 0 ? undershootWeightedSum / engagements : 0.0,
                MeanHitOffset = engagements > 0 ? offsetWeightedSum / engagements : 0.0,
                ExpiredTargets = expired,
                EngagementCount = engagements
            };
        }
    }
}