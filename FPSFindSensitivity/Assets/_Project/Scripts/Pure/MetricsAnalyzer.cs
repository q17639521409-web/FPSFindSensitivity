using System;

namespace FPSFind.Pure
{
    /// <summary>甩枪轨迹指标分析：过冲/欠冲次数与落点偏移（纯算法，时间由调用方传入）。</summary>
    public static class MetricsAnalyzer
    {
        /// <summary>过冲次数：相邻误差符号翻转且翻转前 |误差|&gt;noiseDeg。count 小于 2 返回 0。</summary>
        public static int CountOvershoots(float[] errors, int count, float noiseDeg)
        {
            if (errors == null) throw new ArgumentNullException(nameof(errors));
            if (count < 0 || count > errors.Length) throw new ArgumentOutOfRangeException(nameof(count));
            if (noiseDeg < 0f) throw new ArgumentOutOfRangeException(nameof(noiseDeg));
            if (count < 2) return 0;

            int overshoots = 0;
            for (int i = 1; i < count; i++)
            {
                float prev = errors[i - 1];
                float cur = errors[i];
                // 0 不属于任何一侧，不算穿越；只认正负号真正翻转
                bool crossed = (prev > 0f && cur < 0f) || (prev < 0f && cur > 0f);
                if (crossed && Math.Abs(prev) > noiseDeg)
                {
                    overshoots++;
                }
            }
            return overshoots;
        }

        /// <summary>欠冲次数：停滞(|v|&lt;stallSpeed 且 |e|&gt;minErrorDeg)持续≥minStallSeconds 后 |v|&gt;resumeSpeed。
        /// v[i]=(errors[i]-errors[i-1])/(times[i]-times[i-1])；dt≤0 的帧跳过。count 小于 2 返回 0。</summary>
        public static int CountUndershoots(float[] times, float[] errors, int count,
            float stallSpeed, float resumeSpeed, float minErrorDeg, float minStallSeconds)
        {
            if (times == null) throw new ArgumentNullException(nameof(times));
            if (errors == null) throw new ArgumentNullException(nameof(errors));
            if (count < 0 || count > times.Length || count > errors.Length)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (stallSpeed < 0f) throw new ArgumentOutOfRangeException(nameof(stallSpeed));
            if (resumeSpeed < 0f) throw new ArgumentOutOfRangeException(nameof(resumeSpeed));
            if (minErrorDeg < 0f) throw new ArgumentOutOfRangeException(nameof(minErrorDeg));
            if (minStallSeconds < 0f) throw new ArgumentOutOfRangeException(nameof(minStallSeconds));
            if (count < 2) return 0;

            int undershoots = 0;
            bool stalling = false;
            float stallStart = 0f;
            for (int i = 1; i < count; i++)
            {
                float dt = times[i] - times[i - 1];
                if (dt <= 0f) continue; // 重复/乱序时间戳不参与速度计算，也不打断停滞状态

                float v = (errors[i] - errors[i - 1]) / dt;
                float absV = Math.Abs(v);
                bool stallNow = absV < stallSpeed && Math.Abs(errors[i]) > minErrorDeg;
                if (stallNow)
                {
                    if (!stalling)
                    {
                        stalling = true;
                        stallStart = times[i];
                    }
                }
                else if (stalling)
                {
                    // 停滞中断：只有"够久 + 高速再启动"才计一次；序列结束仍未再启动不计
                    if (times[i] - stallStart >= minStallSeconds && absV > resumeSpeed)
                    {
                        undershoots++;
                    }
                    stalling = false;
                }
            }
            return undershoots;
        }

        /// <summary>落点偏移 = sqrt(yaw²+pitch²)/radius，钳制 [0,1]。</summary>
        public static double HitOffset(float yawErrDeg, float pitchErrDeg, float radiusDeg)
        {
            if (radiusDeg <= 0f) throw new ArgumentOutOfRangeException(nameof(radiusDeg));

            // 用 double 累计平方和，避免大角度下 float 精度损失
            double yaw = yawErrDeg;
            double pitch = pitchErrDeg;
            double offset = Math.Sqrt(yaw * yaw + pitch * pitch) / radiusDeg;
            if (offset < 0.0) return 0.0;
            return offset > 1.0 ? 1.0 : offset;
        }
    }
}