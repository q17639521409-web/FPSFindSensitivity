# M2-01d1 UiKit 扩展（批 I · 控件构建器）

> 批次 I（M2-01d 设置+查找）第 1/3 份。并行任务：M2-01d2（设置页）、M2-01d3（查找页）。
> 跨任务 API 契约逐字固定，签名偏差会导致整体编译失败。

## 1. 目标

为设置页/查找页 uGUI 迁移补齐共享控件构建器：滑块、分段选择、色块行、数值输入框、开关、主按钮样式。
全部**仅构建期调用**（Awake/Open）；SetSelected 等状态方法仅事件回调调用，零分配。

## 2. 开工前必读

1. 本任务书（API 契约逐字固定）
2. docs/CONVENTIONS.md、docs/ARCHITECTURE.md §6 性能红线
3. FPSFindSensitivity/Assets/_Project/Scripts/UI/UiKit.cs（扩展对象，先通读：既有 12 个方法一律不动）
4. FPSFindSensitivity/Assets/_Project/Scripts/UI/UiTheme.cs（色板/字号常量，只读）

## 3. 文件所有权（互斥，越界即违规）

只允许改一个文件：
- FPSFindSensitivity/Assets/_Project/Scripts/UI/UiKit.cs（仅追加，既有成员签名/实现一律不动）

不得改 UiTheme/任何页面/Engine/Pure/测试/docs/asmdef（TMP/InputSystem 引用已齐）。

## 4. API 契约（逐字固定，命名空间 FPSFind.UI）

### 4.1 CreateSlider

```csharp
/// <summary>滑块：PanelPressed 轨道 + Accent 填充 + TextPrimary 手柄（16×20）。
/// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,20)。
/// 轨道/填充 raycastTarget=false；手柄 raycastTarget=true。调用方自行重定位。</summary>
public static UnityEngine.UI.Slider CreateSlider(string name, Transform parent, float min, float max, float value, float width, UnityEngine.Events.UnityAction<float> onValueChanged)
```

结构（全部构建期 new）：
- 根 RectTransform + Background Image（Stretch、UiTheme.PanelPressed、raycastTarget=false）。
- Fill Area（RectTransform，anchor 0..1，offsetMin=(5,0)、offsetMax=(-5,0)）→ Fill Image（UiTheme.Accent、raycastTarget=false，anchor 左拉伸：anchorMin=(0,0)、anchorMax=(0,1)、pivot=(0,0.5)、sizeDelta=(0,0)，由 Slider 驱动宽度）。
- Handle Slide Area（RectTransform，Stretch）→ Handle Image（UiTheme.TextPrimary、raycastTarget=true，anchorMin=anchorMax=(0,0.5)、pivot=(0.5,0.5)、sizeDelta=(16,20)）。
- Slider 组件：targetGraphic=handle、fillRect=fill.rectTransform、handleRect=handle.rectTransform、direction=LeftToRight、minValue=min、maxValue=max、value=value、wholeNumbers=false、transition=ColorTint（colors：normal=TextPrimary、highlighted=白、pressed=PanelHover、disabled 半透明）。
- onValueChanged.AddListener(onValueChanged)（null 时不挂）。

### 4.2 SegmentedControl + CreateSegmented

```csharp
/// <summary>分段选择控件（构建期创建，点击回调驱动 SetSelected）。</summary>
public sealed class SegmentedControl
{
    /// <summary>当前选中下标。</summary>
    public int SelectedIndex { get; private set; }
    /// <summary>切换选中项：仅改颜色（选中=Accent 底+Background 色字，未选=Panel 底+TextSecondary 字），零分配；越界直接 return。</summary>
    public void SetSelected(int index);
}

/// <summary>分段按钮行：labels.Length 个等宽按钮横排（总宽 width、高 height）。
/// labels 为 null 或空 → 返回 null。selectedIndex 越界按 0 处理。
/// 点击第 i 项：先 SetSelected(i) 再回调 onSelect(i)（null 不回调）。
/// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)。</summary>
public static SegmentedControl CreateSegmented(string name, Transform parent, string[] labels, float width, float height, int selectedIndex, UnityEngine.Events.UnityAction<int> onSelect)
```

实现要点：
- 每段按钮根 Image raycastTarget=true + Button（ColorTint 三态同 CreateButton），段宽=width/labels.Length，段 i 锚点 (0,0.5)、pivot (0,0.5)、anchoredPosition=(i*segW, 0)、sizeDelta=(segW-2, height)（段间 2px 缝）。
- 标签 CreateText 居中（FontBody、TextAlignmentOptions.Center），raycastTarget=false。
- SetSelected 只改 Image.color 与标签 TMP.color，不重建字符串、不 new。
- 闭包捕获循环变量用局部副本（`int idx = i;`）。

### 4.3 SwatchRow + CreateSwatchRow

```csharp
/// <summary>色块行（构建期创建）。</summary>
public sealed class SwatchRow
{
    /// <summary>当前选中下标。</summary>
    public int SelectedIndex { get; private set; }
    /// <summary>切换选中项：仅切换各 Outline.enabled（选中=琥珀描边），零分配；越界直接 return。</summary>
    public void SetSelected(int index);
}

/// <summary>色块行：colors.Length 个 swatchSize×swatchSize 色块横排、间距 gap。
/// colors 为 null 或空 → 返回 null。selectedIndex 越界按 0 处理。
/// 每色块预建 Outline（effectColor=Accent、effectDistance=(2,-2)），选中 enabled=true 其余 false。
/// 点击第 i 项：先 SetSelected(i) 再回调 onSelect(i)。
/// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(总宽,swatchSize)。</summary>
public static SwatchRow CreateSwatchRow(string name, Transform parent, Color[] colors, int selectedIndex, float swatchSize, float gap, UnityEngine.Events.UnityAction<int> onSelect)
```

实现要点：色块根 Image color=colors[i]、raycastTarget=true + Button（transition=None，选中态全靠 Outline）；色块 i 锚点 (0,0.5)、pivot (0,0.5)、anchoredPosition=(i*(swatchSize+gap), 0)。

### 4.4 CreateInputField

```csharp
/// <summary>数值/文本输入框：Panel 底 + Border 描边 + 左对齐 TMP 文本（内缩 12）。
/// 根 Image raycastTarget=true；文本 raycastTarget=false。
/// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(width,height)。
/// characterLimit&lt;=0 表示不限。onEndEdit 为 null 不挂。</summary>
public static TMPro.TMP_InputField CreateInputField(string name, Transform parent, string text, float width, float height, int characterLimit, TMPro.TMP_InputField.ContentType contentType, UnityEngine.Events.UnityAction<string> onEndEdit)
```

实现要点：
- 根 Image（Panel、raycastTarget=true）+ Outline（Border、(1,-1)）。
- 文本子节点 CreateText（FontBody、TextPrimary、MidlineLeft），Stretch 后 offsetMin=(12,0)、offsetMax=(-12,0)。
- TMP_InputField：textComponent=该 TMP、text=text、characterLimit、contentType、caretColor=Accent、selectionColor=UiTheme.IntervalBand、caretWidth=2；textViewport=文本 rectTransform（可空，TMP 允许）。
- onEndEdit.AddListener。

### 4.5 CreateToggle

```csharp
/// <summary>开关：24×24 勾选框（PanelPressed 底+Border 描边，选中显示 Accent 内芯）+ 右侧标签。
/// 根 anchor/pivot=(0.5,0.5)、anchoredPosition=0、sizeDelta=(220,28)。
/// 勾选框 raycastTarget=true，其余 false。onValueChanged 为 null 不挂。</summary>
public static UnityEngine.UI.Toggle CreateToggle(string name, Transform parent, string label, bool value, UnityEngine.Events.UnityAction<bool> onValueChanged)
```

实现要点：
- Box Image（24×24、锚点 (0,0.5)、pivot (0,0.5)、anchoredPosition=(0,0)、PanelPressed、raycastTarget=true）+ Outline（Border）。
- Checkmark Image（Box 子节点、Stretch offset 4、Accent、raycastTarget=false）。
- Label CreateText（FontBody、TextPrimary、MidlineLeft、锚点 (0,0.5)、anchoredPosition=(36,0)、sizeDelta=(180,28)）。
- Toggle：targetGraphic=box、graphic=checkmark、toggleTransition=Fade、isOn=value、onValueChanged.AddListener。

### 4.6 StylePrimary

```csharp
/// <summary>把 CreateButton 产物升级为主按钮：底=Accent、hover=亮琥珀、pressed=暗琥珀、标签=Background 深色。
/// button 为 null 直接 return。仅构建期/Open 调用。</summary>
public static void StylePrimary(UnityEngine.UI.Button button)
```

实现要点：
- targetGraphic as Image → color=Accent；colors.normalColor=Accent、highlightedColor=new Color(Accent.r*1.15f clamp01, Accent.g*1.15f clamp01, Accent.b*1.15f clamp01, 1)、pressedColor=Accent*0.8、disabledColor 半透明。
- 标签：button.transform.Find("Label") 取 TextMeshProUGUI → color=UiTheme.Background（找不到跳过）。
- 左侧刻度条（AccentBar）改色 Background（深色衬琥珀底）：transform.Find("AccentBar") 取 Image → color=Background（找不到跳过）。

## 5. 性能红线

- 全部构建方法仅 Awake/Open 调用；方法内允许 new/字符串。
- SetSelected/StylePrimary 零堆分配（只改颜色/enabled）。
- 不引入 Update/协程；不碰光标/输入。

## 6. 纪律

- 语法引号一律 ASCII 直引号；注释中文。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/batchmode/测试（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 7. 交付报告

改动文件清单、契约符合性确认（逐方法）、遇到的问题（如有）。