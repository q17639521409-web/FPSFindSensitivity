# M2-01a1 GraphiteAmber 主题 + 首页 uGUI 迁移

> 批次 F（M2 UI 视觉升级第一步）。并行任务：M2-01a2（TMP 资源导入，Editor 脚本，与你无文件交集）。
> 视觉识别由设计师拍板（PLAN 4.9）：GraphiteAmber「战术仪表」——深石墨底 + 琥珀金主色、直角面板、左侧琥珀刻度条，**刻意区别于 Aim Lab 深蓝霓虹圆角风**。

## 1. 目标

1. 新增 UiTheme 静态主题类：GraphiteAmber 色板/字号/间距常量 + 运行时中文 TMP 字体（一次性创建）。
2. HomePage 从 OnGUI 重写为 uGUI（Canvas + TextMeshProUGUI + Button），功能语义与现状完全一致。
3. UI asmdef 显式添加 Unity.TextMeshPro 引用（asmdef 不自动引用包程序集——项目已踩坑两次）。

其余页面（设置/历史/结算/查找）本批不动，仍 OnGUI；HomePage 在它们打开时隐藏（现有守卫语义）。

## 2. 开工前必读

1. 本任务书
2. PLAN.md 4.9（视觉识别拍板）
3. docs/ARCHITECTURE.md §6（性能红线）、§7（面板分区）
4. docs/CONVENTIONS.md
5. FPSFindSensitivity/Assets/_Project/Scripts/UI/HomePage.cs（你的重写对象，先通读：守卫/文案/按钮语义/灵敏度重载时机全部保留）
6. FPSFindSensitivity/Assets/_Project/Scripts/UI/FPSFind.UI.asmdef（加引用）
7. 参考：SettingsPage.cs / HistoryPage.cs 的 IsOpen 语义（只读）

## 3. 文件所有权（互斥，越界即违规）

只允许改/增三个文件（相对 FPSFindSensitivity/Assets/_Project/）：
- 新增 Scripts/UI/UiTheme.cs
- 重写 Scripts/UI/HomePage.cs
- 改 Scripts/UI/FPSFind.UI.asmdef（仅在 references 数组追加 "Unity.TextMeshPro"，其余不动）
不得改 Engine/Pure/Editor/测试/场景/docs。SceneSetup 不动（HomePage 运行时自建 Canvas/EventSystem，无需场景改动）。

## 4. UiTheme 契约（逐字固定）

```csharp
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
```

## 5. HomePage 重写要求（语义不变，渲染换 uGUI）

### 5.1 保留的语义（逐条对照现版）
- 显示守卫：runner 非空 && !UiSuppressed && State==Idle && finder 非活跃 && 设置页关 && 历史页关。
- 五按钮文案与动作不变：快速查找灵敏度（约 6 分钟）→_finder.Start(true)；正常查找灵敏度（约 14 分钟）→_finder.Start(false)；自由训练（60 秒一轮）→_runner.Restart()；历史成绩→_history.Open()；设置→_settings.Open()。
- interactable 守卫：finder 空→两查找按钮禁用；history/settings 空→对应按钮禁用（Start 时设一次）。
- 灵敏度文案：Start 构建一次 + 设置页从开到关的下一帧重载（现版 Update 逻辑保留，文案赋给 TMP.text）。
- 标题「FPS 灵敏度查找器」/副标题/底部提示文案不变。

### 5.2 uGUI 结构（Awake 一次性构建，禁止逐帧 new）
- 自建根 GameObject「HomeCanvas」：Canvas（ScreenSpaceOverlay，sortingOrder=10）+ CanvasScaler（ScaleWithScreenSize，1920×1080，matchWidthOrHeight=0.5）+ GraphicRaycaster。
- EventSystem：FindObjectOfType<EventSystem>() 为空则自建「EventSystem」+ EventSystem + StandaloneInputModule（activeInputHandler=Both 下可用）；记录是否自建。
- 全屏背景 Image（UiTheme.Background，anchors 拉伸）；中央列 RectTransform（anchor 0.5/0.5，宽 640）。
- 标题 TMP（FontTitle，TextPrimary）+ 副标题（FontSubtitle，TextSecondary）；标题下一条琥珀细线（Image Accent，高 2）。
- 灵敏度面板：Image Panel + 左侧琥珀刻度条（Image Accent，宽 AccentBarWidth）+ TMP 正文（FontBody，TextPrimary，左对齐，两行文案）。
- 五按钮：根 Image Panel + Button（ColorTint：normal=Panel，highlighted=PanelHover，pressed=PanelPressed，disabled=Panel 半透明）；左侧琥珀刻度条；TMP 标签（FontBody，TextPrimary，左对齐内缩 20）。按钮高 ButtonHeight，间距 12。
- 底部提示 TMP（FontHint，TextSecondary，居中）。
- 所有 TMP：font=UiTheme.Font（Awake 先 EnsureFont）、raycastTarget=false（按钮根 Image 除外）；布局用固定 anchoredPosition/sizeDelta（不用 LayoutGroup，避免重建开销）。
- onClick 在 Awake 接线一次（闭包读字段，点击时取最新引用）。

### 5.3 可见性与生命周期
- Update：守卫结果与上帧不同才切 _canvas.enabled（平时仅布尔比较，零 GC）；设置页关闭重载逻辑保留。
- OnDestroy：Destroy 自建 Canvas 根与自建 EventSystem（仅自建的）。
- 删除全部 OnGUI/GUIStyle 代码。

## 6. 性能红线

- 构建期（Awake/Start）允许一次性分配；Update/可见期逐帧零 GC（无字符串拼接、无 new、无 LINQ）。
- 动态字体图集补字形只发生在文案变化时（开页/重载），对局中首页隐藏，不影响热路径。
- 语法引号 ASCII 直引号；注释中文。

## 7. 约束

- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/batchmode/测试（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 8. 最终回复格式

改动文件清单、关键实现点、语义保留自查（5.1 逐条）、遇到的问题（如有）。