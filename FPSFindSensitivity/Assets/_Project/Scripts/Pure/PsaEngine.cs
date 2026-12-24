using System;

namespace FPSFind.Pure
{
    /// <summary>PSA 模式配置：轮数与每轮 spread 序列（长度必须等于 RoundCount）。</summary>
    public struct PsaSettings
    {
        /// <summary>总轮数，必须大于 0。</summary>
        public int RoundCount;

        /// <summary>每轮 spread 序列，长度必须等于 RoundCount，使用到的 spread 须落在 (0,1)。</summary>
        public float[] Spreads;
    }

    /// <summary>PSA（Perfect Sensitivity Approximation）收敛纯算法：逐轮候选、基线更新与最终推荐区间（ARCHITECTURE §4）。</summary>
    public static class PsaEngine
    {
        /// <summary>快速模式：3 轮，spread 0.50/0.30/0.15，末轮区间 ±7.5%。每次返回新实例（含新数组），防外部篡改。</summary>
        public static PsaSettings Quick => new PsaSettings
        {
            RoundCount = 3,
            Spreads = new[] { 0.50f, 0.30f, 0.15f }
        };

        /// <summary>正常模式：7 轮，spread 0.50/0.50/0.40/0.30/0.20/0.10/0.05，末轮区间 ±2.5%。每次返回新实例（含新数组），防外部篡改。</summary>
        public static PsaSettings Normal => new PsaSettings
        {
            RoundCount = 7,
            Spreads = new[] { 0.50f, 0.50f, 0.40f, 0.30f, 0.20f, 0.10f, 0.05f }
        };

        /// <summary>第 roundIndex 轮（0 起）的两个候选 cm/360：low=base*(1-spread)，high=base*(1+spread)。</summary>
        public static void GetCandidates(float baseCmPer360, PsaSettings settings, int roundIndex,
            out float low, out float high)
        {
            if (baseCmPer360 <= 0f) throw new ArgumentOutOfRangeException(nameof(baseCmPer360));
            ValidateSettings(settings);
            if (roundIndex < 0 || roundIndex >= settings.RoundCount)
                throw new ArgumentOutOfRangeException(nameof(roundIndex));

            float spread = settings.Spreads[roundIndex];
            ValidateSpread(spread);

            low = baseCmPer360 * (1f - spread);
            high = baseCmPer360 * (1f + spread);
        }

        /// <summary>用户选定候选后更新基线：nextBase=(base+chosen)/2（ARCHITECTURE §4）。</summary>
        public static float NextBase(float baseCmPer360, float chosenCmPer360)
        {
            if (baseCmPer360 <= 0f) throw new ArgumentOutOfRangeException(nameof(baseCmPer360));
            if (chosenCmPer360 <= 0f) throw new ArgumentOutOfRangeException(nameof(chosenCmPer360));

            return (baseCmPer360 + chosenCmPer360) / 2f;
        }

        /// <summary>最终推荐区间：center*(1±lastSpread/2)，lastSpread=Spreads[RoundCount-1]。</summary>
        public static void GetFinalInterval(float centerCmPer360, PsaSettings settings,
            out float low, out float high)
        {
            if (centerCmPer360 <= 0f) throw new ArgumentOutOfRangeException(nameof(centerCmPer360));
            ValidateSettings(settings);

            float lastSpread = settings.Spreads[settings.RoundCount - 1];
            ValidateSpread(lastSpread);

            float halfSpread = lastSpread / 2f;
            low = centerCmPer360 * (1f - halfSpread);
            high = centerCmPer360 * (1f + halfSpread);
        }

        // 配置整体合法性：数组存在、轮数为正且与数组长度一致；不校验未被使用的 spread
        private static void ValidateSettings(PsaSettings settings)
        {
            if (settings.Spreads == null)
                throw new ArgumentNullException(nameof(settings.Spreads));
            if (settings.RoundCount <= 0)
                throw new ArgumentException("RoundCount 必须大于 0。", nameof(settings));
            if (settings.Spreads.Length != settings.RoundCount)
                throw new ArgumentException("Spreads.Length 必须等于 RoundCount。", nameof(settings));
        }

        // 合法范围 (0,1)：构造配置时不校验，只在实际用到该 spread 时校验（spec M1-08a §2）
        private static void ValidateSpread(float spread)
        {
            if (spread <= 0f || spread >= 1f)
                throw new ArgumentException("spread 必须落在开区间 (0,1)。", "settings.Spreads");
        }
    }
}