namespace FPSFind.Pure
{
    /// <summary>会话级指标聚合（POCO）。</summary>
    public struct SessionMetrics
    {
        public int EngagementCount;      // 命中次数（每次命中=一次甩枪结算）
        public double OvershootRate;     // 有过冲的甩枪占比 0~1
        public double UndershootRate;    // 有欠冲的甩枪占比 0~1
        public double MeanHitOffset;     // 平均落点偏移 0~1
    }
}