# M2-01c1 UiKit 共享构建器（批 H 第 1/3 份）

> 并行任务：M2-01c2（HudBar/Crosshair/TaskRunner/SceneSetup）、M2-01c3（历史页/曲线）。
> 本任务产出的 API 契约被另两个 agent 逐字引用，签名偏差会导致整体编译失败。

## 1. 目标

把 HomePage/ResultsPage 已验证的 uGUI 构建写法抽取为静态工具类 UiKit，供 HUD、历史页及后续批（设置/查找/首页增强）复用。**只构建期使用**（Awake/Open），不参与逐帧路径。

## 2. 开工前必读

1. 本任务书（API 契约逐字固定）
2. docs/CONVENTIONS.md、docs/ARCHITECTURE.md §6 性能红线、§7 面板分区
3. 写法范本（逐方法对照，语义必须一致）：FPSFindSensitivity/Assets/_Project/Scripts/UI/HomePage.cs 的 CreateRect/CreateImage/CreateText/PlaceTop/Stretch/CreateAccentBar/CreateButton/BuildUi 中 Canvas 与 EventSystem 段
4. FPSFindSensitivity/Assets/_Project/Scripts/UI/UiTheme.cs（色板/字号常量，只读不改）

## 3. 文件所有权（互斥，越界即违规）

只允许新增一个文件：
- FPSFindSensitivity/Assets/_Project/Scripts/UI/UiKit.cs

不得改 UiTheme/HomePage/ResultsPage/任何其他文件。HomePage 等既有页面**本批不迁移**到 UiKit（后续批逐步替换，避免回归面扩大）。

## 4. API 契约（逐字固定）

命名空间 FPSFind.UI，静态类 UiKit。全部方法只在构建期调用；方法内允许 new（构建期分配合法）。

```csharp
/// <summary>GraphiteAmber uGUI 共享构建器（批 H）：仅构建期调用（Awake/Open），逐帧路径禁用。</summary>
public static class UiKit
{
    /// <summary>空 RectTransform 节点，SetParent(parent, false)。</summary>
    public static RectTransform CreateRect(string name, Transform parent);

    /// <summary>Image 节点：指定色、raycastTarget=false。</summary>
    public static Image CreateImage(string name, Transform parent, Color color);

    /// <summary>中文 TMP 文本：UiTheme.Font、raycastTarget=false、enableWordWrapping=true。调用前须 UiTheme.EnsureFont()。</summary>
    public static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment);

    /// <summary>等宽数字 TMP 文本：UiTheme.NumberFont，其余同 CreateText。调用前须 UiTheme.EnsureNumberFont()。</summary>
    public static TextMeshProUGUI CreateNumber(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment);

    /// <summary>以父顶边为基准的固定坐标：anchor/pivot=(0.5,1)，anchoredPosition=(0,-top)，sizeDelta=(width,height)。</summary>
    public static void PlaceTop(RectTransform rect, float top, float width, float height);

    /// <summary>拉伸铺满父级：anchor 0..1，offset 全 0。</summary>
    public static void Stretch(RectTransform rect);

    /// <summary>左侧琥珀刻度条：贴左缘、随父高度拉伸、宽 UiTheme.AccentBarWidth、raycastTarget=false。</summary>
    public static void CreateAccentBar(RectTransform parent);

    /// <summary>面板：Panel 底色 + Outline 细边框（UiTheme.Border，effectDistance=(1,-1)）+ 可选左侧琥珀刻度条。
    /// anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)；返回根 Image（raycastTarget=false），调用方自行重定位。</summary>
    public static Image CreatePanel(string name, Transform parent, float width, float height, bool accentBar);

    /// <summary>按钮：Panel 底 + 三态 ColorTint（normal=Panel / highlighted=PanelHover / pressed=PanelPressed / disabled=Panel 半透明 0.5）
    /// + 左侧琥珀刻度条 + 左对齐标签（FontBody、TextPrimary、内缩 20、MidlineLeft）。
    /// 根 Image raycastTarget=true（唯一接收射线的图形）；anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)。
    /// onClick 经 AddListener 挂接。返回 Button。</summary>
    public static Button CreateButton(string name, Transform parent, string label, float width, float height, UnityEngine.Events.UnityAction onClick);

    /// <summary>根 Canvas：ScreenSpaceOverlay + 指定 sortingOrder + CanvasScaler（ScaleWithScreenSize，1920×1080，matchWidthOrHeight=0.5）+ GraphicRaycaster。
    /// 根 GameObject 名=name，无父级。enabled 初始 false（调用方守卫点亮）。返回 Canvas。</summary>
    public static Canvas CreateCanvas(string name, int sortingOrder);

    /// <summary>EventSystem 复用：场景已有则返回 null；否则新建 EventSystem+StandaloneInputModule 并返回该 GameObject（调用方 OnDestroy 负责 Destroy）。</summary>
    public static GameObject EnsureEventSystem();
}
```

实现要点：
- CreateButton 的标签子节点用 CreateText 建，锚点 (0,0.5)、pivot (0,0.5)、anchoredPosition=(20,0)、sizeDelta=(width-40, height)。
- CreatePanel 的 Outline 用 UnityEngine.UI.Outline 组件（AddComponent），effectColor=UiTheme.Border、effectDistance=new Vector2(1f,-1f)。
- CreateCanvas 不创建 EventSystem（职责分离，调用方按需 EnsureEventSystem）。
- 语法引号一律 ASCII 直引号；注释中文。

## 5. 验收

- 编译通过（设计师集中跑 batchmode）。
- 与 HomePage 对应方法逐行语义一致（除 CreateButton 尺寸参数化、CreatePanel/Outline/CreateNumber/CreateCanvas/EnsureEventSystem 为新增）。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/测试、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

最终回复：改动文件清单、契约符合性确认（逐方法）、遇到的问题（如有）。