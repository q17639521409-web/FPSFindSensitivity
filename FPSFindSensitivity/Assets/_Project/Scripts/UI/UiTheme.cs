using TMPro;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>GraphiteAmber「战术仪表」主题（PLAN 4.9）：深石墨 + 琥珀金，区别于 Aim Lab 深蓝霓虹。静态只读，零逐帧分配。</summary>
    public static class UiTheme
    {
        public static readonly Color Background   = new Color32(0x14, 0x16, 0x1A, 0xFF); // 深石墨底（无蓝调）
        public static readonly Color Panel        = new Color32(0x1C, 0x1F, 0x24, 0xFF); // 面板底
        public static readonly Color PanelHover   = new Color32(0x26, 0x2A, 0x31, 0xFF);
        public static readonly Color PanelPressed = new Color32(0x10, 0x12, 0x15, 0xFF);
        public static readonly Color Accent       = new Color32(0xFF, 0xB0, 0x00, 0xFF); // 琥珀金主色
        public static readonly Color TextPrimary  = new Color32(0xF2, 0xF0, 0xEB, 0xFF); // 暖白
        public static readonly Color TextSecondary= new Color32(0x8A, 0x8F, 0x98, 0xFF); // 暖灰
        public static readonly Color Border       = new Color32(0x3A, 0x3F, 0x47, 0xFF); // 细边框

        public const float FontTitle = 34f;
        public const float FontSubtitle = 16f;
        public const float FontBody = 18f;
        public const float FontHint = 14f;
        public const float FontBigNumber = 40f;
        public const float Spacing = 16f;
        public const float ButtonHeight = 52f;
        public const float AccentBarWidth = 4f;

        /// <summary>中文 TMP 字体（动态图集，按需补字形）。EnsureFont 后可用。</summary>
        public static TMP_FontAsset Font { get; private set; }

        /// <summary>一次性创建：系统微软雅黑 → 动态 TMP 字体资产（TMP 默认字体无 CJK 字形，必须走 OS 字体）。重复调用直接 return。</summary>
        public static void EnsureFont()
        {
            if (Font != null) return;
            var osFont = UnityEngine.Font.CreateDynamicFontFromOSFont("Microsoft YaHei", 32);
            Font = TMP_FontAsset.CreateFontAsset(osFont);
        }
    }
}