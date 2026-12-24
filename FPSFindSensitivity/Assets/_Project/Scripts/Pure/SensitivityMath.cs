using System;

namespace FPSFind.Pure
{
    /// <summary>灵敏度物理单位换算（cm/360 ↔ 游戏灵敏度）。</summary>
    public static class SensitivityMath
    {
        /// <summary>由 DPI、游戏灵敏度与 yaw 计算 cm/360。</summary>
        public static double CmPer360(double dpi, double sensitivity, double yaw)
        {
            if (dpi <= 0) throw new ArgumentOutOfRangeException(nameof(dpi));
            if (sensitivity <= 0) throw new ArgumentOutOfRangeException(nameof(sensitivity));
            if (yaw <= 0) throw new ArgumentOutOfRangeException(nameof(yaw));

            return 360 * 2.54 / (dpi * sensitivity * yaw);
        }

        /// <summary>由 DPI、cm/360 与 yaw 反算游戏灵敏度。</summary>
        public static double SensitivityFromCmPer360(double dpi, double cmPer360, double yaw)
        {
            if (dpi <= 0) throw new ArgumentOutOfRangeException(nameof(dpi));
            if (cmPer360 <= 0) throw new ArgumentOutOfRangeException(nameof(cmPer360));
            if (yaw <= 0) throw new ArgumentOutOfRangeException(nameof(yaw));

            return 360 * 2.54 / (dpi * cmPer360 * yaw);
        }

        /// <summary>每鼠标计数对应的视角度数（deg/count）。</summary>
        public static double DegreesPerCount(double dpi, double cmPer360)
        {
            if (dpi <= 0) throw new ArgumentOutOfRangeException(nameof(dpi));
            if (cmPer360 <= 0) throw new ArgumentOutOfRangeException(nameof(cmPer360));

            return 360 * 2.54 / (dpi * cmPer360);
        }
    }
}