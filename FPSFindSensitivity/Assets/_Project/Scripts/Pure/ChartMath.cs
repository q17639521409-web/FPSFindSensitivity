using System;

namespace FPSFind.Pure
{
    /// <summary>图表归一化与刻度纯逻辑（M2-01b1）：雷达六维/条形归一化/区间标尺刻度。</summary>
    public static class ChartMath
    {
        /// <summary>雷达轴数。</summary>
        public const int RadarAxisCount = 6;

        /// <summary>
        /// 六维归一化填充 output[0..5]，每轴 clamp [0,1]。轴序与公式：
        /// 0 命中率 = Accuracy；
        /// 1 速度 = Hits / DurationSeconds * 60 / 120（DurationSeconds&lt;=0 时该轴 0）；
        /// 2 稳定 = 1 - OvershootRate / 0.5；
        /// 3 到位 = 1 - UndershootRate / 0.5；
        /// 4 落点 = 1 - MeanHitOffset；
        /// 5 到位时间 = (1500 - AvgTimeToHitMs) / 1200。
        /// output 为 null 或长度 &lt; 6：直接 return，不抛异常。
        /// </summary>
        public static void RadarValues(SessionResult r, float[] output)
        {
            if (output == null || output.Length < RadarAxisCount) return;

            // 全程 double 计算再转 float，避免 float 中间精度损失
            output[0] = Clamp01(r.Accuracy);
            output[1] = r.DurationSeconds <= 0f
                ? 0f
                : Clamp01((double)r.Hits / r.DurationSeconds * 60.0 / 120.0);
            output[2] = Clamp01(1.0 - r.OvershootRate / 0.5);
            output[3] = Clamp01(1.0 - r.UndershootRate / 0.5);
            output[4] = Clamp01(1.0 - r.MeanHitOffset);
            output[5] = Clamp01((1500.0 - r.AvgTimeToHitMs) / 1200.0);
        }

        /// <summary>
        /// 条形归一化：output[i] = scores[i] / max(scores[0..count])，clamp [0,1]。
        /// scores/output 为 null、count&lt;=0、count 超过任一数组长度：直接 return。
        /// max&lt;=0：output[0..count] 全填 0。
        /// </summary>
        public static void BarFractions(float[] scores, int count, float[] output)
        {
            if (scores == null || output == null) return;
            if (count <= 0 || count > scores.Length || count > output.Length) return;

            // NaN 与任何数比较均为 false，天然被排除出 max
            double max = 0.0;
            for (int i = 0; i < count; i++)
            {
                if (scores[i] > max) max = scores[i];
            }

            if (max <= 0.0)
            {
                for (int i = 0; i < count; i++) output[i] = 0f;
                return;
            }

            for (int i = 0; i < count; i++)
            {
                output[i] = Clamp01(scores[i] / max);
            }
        }

        /// <summary>
        /// 区间标尺刻度（nice-number 算法），返回刻度数（&lt;=9），写入 ticks[0..count)。
        /// ticks 为 null 或长度 &lt; 9、low/high 为 NaN：返回 0。
        /// low &gt;= high：返回 1，ticks[0] = low。
        /// 算法：step = NiceNumber((high-low)/5, round=true)；
        /// start = Floor(low/step)*step；end = Ceiling(high/step)*step；
        /// count = Round((end-start)/step)+1；若 count&gt;9 则 step*=2 重算（至多 8 次）；
        /// ticks[i] = start + i*step。
        /// NiceNumber(x, round)：exp=Floor(Log10(x))，f=x/10^exp；
        /// round 时 f&lt;1.5→1、f&lt;3→2、f&lt;7→5、否则 10；返回 nf*10^exp。
        /// </summary>
        public static int IntervalTicks(double low, double high, double[] ticks)
        {
            if (ticks == null || ticks.Length < 9) return 0;
            // Infinity 与 NaN 一并挡下，防止后续扩 step 循环无法收敛
            if (double.IsNaN(low) || double.IsNaN(high) ||
                double.IsInfinity(low) || double.IsInfinity(high)) return 0;

            if (low >= high)
            {
                ticks[0] = low;
                return 1;
            }

            double step = NiceNumber((high - low) / 5.0, true);
            // 极小区间可能下溢为 0 步长：退化为单刻度，避免除零
            if (!(step > 0.0) || double.IsInfinity(step))
            {
                ticks[0] = low;
                return 1;
            }

            double start = Math.Floor(low / step) * step;
            double end = Math.Ceiling(high / step) * step;
            int count = (int)Math.Round((end - start) / step) + 1;

            // 边界外扩可能使刻度超 9：倍增步长重算，至多 8 次
            int retries = 0;
            while (count > 9 && retries < 8)
            {
                step *= 2.0;
                start = Math.Floor(low / step) * step;
                end = Math.Ceiling(high / step) * step;
                count = (int)Math.Round((end - start) / step) + 1;
                retries++;
            }

            // 契约兜底：任何输入都保证返回 <=9
            if (count > 9) count = 9;

            for (int i = 0; i < count; i++)
            {
                ticks[i] = start + i * step;
            }
            return count;
        }

        /// <summary>clamp 到 [0,1]；NaN 视为 0，保证守卫输入不产生 NaN 输出。</summary>
        private static float Clamp01(double v)
        {
            if (double.IsNaN(v)) return 0f;
            if (v <= 0.0) return 0f;
            if (v >= 1.0) return 1f;
            return (float)v;
        }

        /// <summary>nice-number：把 x 取整到 1/2/5×10^n 序列（round=true 用四舍五入阈值）。</summary>
        private static double NiceNumber(double x, bool round)
        {
            // 非法输入返回 0，由调用方兜底
            if (double.IsNaN(x) || x <= 0.0) return 0.0;

            double exp = Math.Floor(Math.Log10(x));
            double f = x / Math.Pow(10.0, exp);
            double nf;
            if (round)
            {
                if (f < 1.5) nf = 1.0;
                else if (f < 3.0) nf = 2.0;
                else if (f < 7.0) nf = 5.0;
                else nf = 10.0;
            }
            else
            {
                // 非 round 分支取上界（标准 nice-number 算法，本 spec 仅用 round=true）
                if (f <= 1.0) nf = 1.0;
                else if (f <= 2.0) nf = 2.0;
                else if (f <= 5.0) nf = 5.0;
                else nf = 10.0;
            }
            return nf * Math.Pow(10.0, exp);
        }
    }
}