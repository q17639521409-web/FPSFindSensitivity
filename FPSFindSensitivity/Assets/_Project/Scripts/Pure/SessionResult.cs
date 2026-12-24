namespace FPSFind.Pure
{
    /// <summary>一局任务的结算数据（纯 POCO，无 UnityEngine）。</summary>
    public struct SessionResult
    {
        public int Shots;
        public int Hits;
        public double Accuracy;      // 0~1
        public int Score;
        public double AvgTimeToHitMs; // 靶子出现→被命中的平均毫秒；无命中为 0
        public float DurationSeconds;
    }
}