using System;

namespace FPSFind.Pure
{
    /// <summary>静态靶会话计分：命中率与得分（纯逻辑，可单测）。</summary>
    public static class TaskScoring
    {
        /// <summary>命中率 = hits/shots；shots==0 返回 0。</summary>
        public static double Accuracy(int shots, int hits)
        {
            Validate(shots, hits);
            return shots == 0 ? 0 : (double)hits / shots;
        }

        /// <summary>得分 = hits*100 - (shots-hits)*25，下限 0。</summary>
        public static int Score(int shots, int hits)
        {
            Validate(shots, hits);
            return Math.Max(0, hits * 100 - (shots - hits) * 25);
        }

        private static void Validate(int shots, int hits)
        {
            if (shots < 0) throw new ArgumentOutOfRangeException(nameof(shots));
            if (hits < 0) throw new ArgumentOutOfRangeException(nameof(hits));
            if (hits > shots) throw new ArgumentOutOfRangeException(nameof(hits));
        }
    }
}