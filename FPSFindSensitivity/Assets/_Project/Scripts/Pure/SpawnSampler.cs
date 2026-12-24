using System;

namespace FPSFind.Pure
{
    /// <summary>出生点拒绝采样：候选点与所有已占位点保持最小球心距，不合格重抽。</summary>
    public static class SpawnSampler
    {
        /// <summary>拒绝采样找不重叠出生点。找到返回 true；maxAttempts 次仍失败返回 false，
        /// x/y 输出最后一次候选（调用方自行决定兜底）。rng 由调用方传入，保证可测试/可复现。</summary>
        public static bool TrySample(
            float minX, float maxX, float minY, float maxY,
            float minCenterDistance,
            float[] occupiedX, float[] occupiedY, int occupiedCount,
            int maxAttempts, System.Random rng,
            out float x, out float y)
        {
            if (minX >= maxX) throw new ArgumentOutOfRangeException(nameof(minX));
            if (minY >= maxY) throw new ArgumentOutOfRangeException(nameof(minY));
            if (minCenterDistance < 0f) throw new ArgumentOutOfRangeException(nameof(minCenterDistance));
            if (maxAttempts <= 0) throw new ArgumentOutOfRangeException(nameof(maxAttempts));
            if (occupiedCount < 0 || occupiedCount > occupiedX.Length || occupiedCount > occupiedY.Length)
                throw new ArgumentOutOfRangeException(nameof(occupiedCount));
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            float minDistSq = minCenterDistance * minCenterDistance;
            x = 0f;
            y = 0f;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                x = minX + (float)rng.NextDouble() * (maxX - minX);
                y = minY + (float)rng.NextDouble() * (maxY - minY);

                bool accepted = true;
                for (int i = 0; i < occupiedCount; i++)
                {
                    float dx = x - occupiedX[i];
                    float dy = y - occupiedY[i];
                    if (dx * dx + dy * dy < minDistSq)
                    {
                        accepted = false;
                        break;
                    }
                }
                if (accepted) return true;
            }
            return false;
        }
    }
}