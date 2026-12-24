namespace FPSFind.Pure
{
    /// <summary>一局任务的结算数据（纯 POCO，无 UnityEngine）。</summary>
    [System.Serializable]
    public struct SessionResult
    {
        public int Shots;
        public int Hits;
        public double Accuracy;      // 0~1
        public int Score;
        public double AvgTimeToHitMs; // 靶子出现→被命中的平均毫秒；无命中为 0
        public float DurationSeconds;
        public double OvershootRate;  // 有过冲的甩枪占比 0~1
        public double UndershootRate; // 有欠冲的甩枪占比 0~1
        public double MeanHitOffset;  // 平均落点偏移 0~1（0=靶心 1=靶边缘）
        public int ExpiredTargets;    // RapidSingle 过期未命中数；其他模式恒 0
        public int EngagementCount;   // 本段参与分析的甩枪次数（加权聚合用）
    }
}