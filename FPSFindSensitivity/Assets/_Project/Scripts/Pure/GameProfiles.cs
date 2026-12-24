using System;

namespace FPSFind.Pure
{
    /// <summary>游戏配置文件库：yaw 常量、推荐水平 FOV、换算入口。M1 支持 cs2 / valorant。</summary>
    public static class GameProfiles
    {
        /// <summary>支持的游戏 id（小写）。</summary>
        public static readonly string[] SupportedGames = { "cs2", "valorant" };

        /// <summary>是否支持（忽略大小写与首尾空白；null/空/不支持 → false）。</summary>
        public static bool IsSupported(string game)
        {
            if (string.IsNullOrWhiteSpace(game)) return false;
            string id = game.Trim().ToLowerInvariant();
            return id == "cs2" || id == "valorant";
        }

        /// <summary>yaw 常量：cs2=0.022，valorant=0.07。不支持/null → ArgumentException。</summary>
        public static double GetYaw(string game)
        {
            switch (Normalize(game))
            {
                case "cs2": return 0.022;
                case "valorant": return 0.07;
                default: throw new ArgumentException($"Unsupported game: '{game}'.", nameof(game));
            }
        }

        /// <summary>推荐水平 FOV：cs2=106.26，valorant=103。不支持/null → ArgumentException。</summary>
        public static float GetRecommendedHorizontalFov(string game)
        {
            switch (Normalize(game))
            {
                case "cs2": return 106.26f;
                case "valorant": return 103f;
                default: throw new ArgumentException($"Unsupported game: '{game}'.", nameof(game));
            }
        }

        /// <summary>游戏灵敏度 → cm/360（内部走 SensitivityMath.CmPer360，守卫由其抛出）。</summary>
        public static double ToCmPer360(string game, double dpi, double sensitivity)
        {
            // 先取 yaw：不支持的游戏在委托换算前即抛 ArgumentException
            double yaw = GetYaw(game);
            return SensitivityMath.CmPer360(dpi, sensitivity, yaw);
        }

        /// <summary>cm/360 → 游戏灵敏度（内部走 SensitivityMath.SensitivityFromCmPer360）。</summary>
        public static double ToGameSensitivity(string game, double dpi, double cmPer360)
        {
            double yaw = GetYaw(game);
            return SensitivityMath.SensitivityFromCmPer360(dpi, cmPer360, yaw);
        }

        // 统一 id 归一化：null/空白返回 null，避免 Trim 空引用
        private static string Normalize(string game)
        {
            return string.IsNullOrWhiteSpace(game) ? null : game.Trim().ToLowerInvariant();
        }
    }
}