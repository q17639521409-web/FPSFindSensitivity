# M2-01d2 设置页 uGUI + 准心实时预览（批 I）

> 批次 I（M2-01d 设置+查找）第 2/3 份。并行任务：M2-01d1（UiKit 扩展）、M2-01d3（查找页）。
> 跨任务 API 契约逐字固定，签名偏差会导致整体编译失败。

## 1. 目标

SettingsPage 从 OnGUI 重写为 uGUI（GraphiteAmber 战术仪表风）：2×2 面板分组保留，升级为
分段按钮/滑块/色块/输入框+步进/开关，**准心实时预览**、**靶色预览球**、**每面板恢复默认 + 差异琥珀点**。
功能语义与现版完全一致（保存/取消/应用链路、首帧 Update 应用时序）。

## 2. 开工前必读

1. 本任务书（布局常量/语义不变式逐字固定）
2. docs/UI_OPTIMIZATION_PLAN.md §4 全局规范、§5.6 设置页目标设计
3. docs/ARCHITECTURE.md §6 性能红线、§7 面板分区；docs/CONVENTIONS.md
4. FPSFindSensitivity/Assets/_Project/Scripts/UI/SettingsPage.cs（重写对象，先通读：Open/Close/Start/Update/ApplyAll/SelectGame/UpdateCmText/ApplyCrosshair/NextFpsCap 全部语义保留）
5. 写法范本：Scripts/UI/HomePage.cs（Awake 构建/Update 布尔守卫/OnDestroy 清理）、Scripts/UI/HistoryPage.cs（UiKit 用法）
6. Scripts/UI/Crosshair.cs（只读：ApplySettings 字段映射——armLength=size+2、thickness=2、dotSize=2、ringSize=(size+2)*4、圆环内外半径比 12/16..14/16；预览按同比例放大）
7. Scripts/Pure/DataModels.cs（AppSettings 默认值）、GameProfiles.cs、Scripts/Engine/PersistenceService.cs（只读）

## 3. 文件所有权（互斥，越界即违规）

只允许改/增两个文件（相对 FPSFindSensitivity/Assets/_Project/）：
- 重写 Scripts/UI/SettingsPage.cs
- 新增 Scripts/UI/CrosshairPreview.cs

不得改 UiKit/UiTheme/HomePage/其他页面/Engine/Pure/Editor/测试/docs/asmdef。
SceneSetup 已挂 SettingsPage，无场景改动。

## 4. 跨任务契约（并行 agent M2-01d1 正在实现，按契约编码，不得自行实现、不得更改签名）

FPSFind.UI.UiKit 新增（既有 CreateRect/CreateImage/CreateText/CreateNumber/PlaceTop/Stretch/CreateAccentBar/CreatePanel/CreateButton/CreateCanvas/EnsureEventSystem 不变）：

```csharp
UnityEngine.UI.Slider CreateSlider(string name, Transform parent, float min, float max, float value, float width, UnityEngine.Events.UnityAction<float> onValueChanged)
SegmentedControl CreateSegmented(string name, Transform parent, string[] labels, float width, float height, int selectedIndex, UnityEngine.Events.UnityAction<int> onSelect)   // labels null/空→null
SwatchRow CreateSwatchRow(string name, Transform parent, Color[] colors, int selectedIndex, float swatchSize, float gap, UnityEngine.Events.UnityAction<int> onSelect)            // colors null/空→null
TMPro.TMP_InputField CreateInputField(string name, Transform parent, string text, float width, float height, int characterLimit, TMPro.TMP_InputField.ContentType contentType, UnityEngine.Events.UnityAction<string> onEndEdit)
UnityEngine.UI.Toggle CreateToggle(string name, Transform parent, string label, bool value, UnityEngine.Events.UnityAction<bool> onValueChanged)
void StylePrimary(UnityEngine.UI.Button button)
// SegmentedControl.SelectedIndex / SetSelected(int)；SwatchRow.SelectedIndex / SetSelected(int)（越界 return，零分配）
```

编译时若这些成员暂缺属并行时序问题，设计师集中处理，你按契约写即可。

## 5. CrosshairPreview（新增，MaskableGraphic）

命名空间 FPSFind.UI，类名 CrosshairPreview：

```csharp
/// <summary>准心实时预览（设置页）：按 CrosshairSettings 画放大 3 倍的准心样例，所见即所得。</summary>
public class CrosshairPreview : UnityEngine.UI.MaskableGraphic
{
    /// <summary>应用设置并重建网格；null 直接 return。仅设置变更时调用（非逐帧）。</summary>
    public void SetSettings(FPSFind.Pure.CrosshairSettings s);
}
```

实现要点：
- 字段缓存 style/color/size/gap/outline/centerDot；color 经 ColorUtility.TryParseHtmlString（失败保持旧色）。
- 绘制比例与 Crosshair 完全一致再乘 Scale=3：armLength=(size+2)*3、thickness=2*3、gap=gap*3、dotSize=2*3、ringSize=(size+2)*4*3。
- cross：四臂 quad（上/下/左/右，位置公式与 Crosshair.OnGUI 相同，中心=rect 中心）；outline=true 先画黑色描边底（thickness+2、length+2 同位）；centerDot 画中心点。
- dot：只画中心点（dotSize*2 见方，与 Crosshair 一致：d=_dotSize*2）。
- circle：圆环 32 段 quad 环带，内径=ringSize*0.5*12/16、外径=ringSize*0.5*14/16；cos/sin 用**静态预计算 float[33]**（构建期一次），OnPopulateMesh 零三角函数调用零分配。
- OnPopulateMesh：vh.Clear() + AddQuad 模式（照抄 BarChart.AddQuad：UIVertex.simpleVert、左下→左上→右上→右下绕序、AddTriangle 两三角）；**零堆分配**。
- raycastTarget=false（Awake 或构造后设置）。

## 6. SettingsPage uGUI 布局（常量逐字固定）

Canvas：`UiKit.CreateCanvas("SettingsCanvas", 10)` + EnsureEventSystem（自建才 OnDestroy 清理）；全屏 Background（UiTheme.Background，Stretch）。
内容列宽 960 居中（anchor/pivot 0.5）；标题「设置」FontTitle + 琥珀分隔线（沿用 HomePage 模式）。

| 常量 | 值 |
|---|---|
| PanelWidth / PanelHeight | 472 / 320 |
| PanelGap | 16 |
| 面板内边距 Pad | 20 |
| 面板标题 | FontBody 加粗感（fontSize 20）、TextPrimary、左上 |
| 恢复默认按钮 | 110×28、面板右上角、标签「恢复默认」 |
| 差异琥珀点 | 8×8 Image（Accent），面板标题右侧，enabled=该面板与默认值有差异 |
| 底部按钮 | 保存并返回 220×48（StylePrimary）/ 取消 220×48，间距 24 |

2×2 网格（CreatePanel，accentBar=true）：

**A 游戏与灵敏度（左上）**
- 分段 CS2/Valorant：CreateSegmented（宽 240 高 36），选中项随 settings.gameProfile。
- DPI 行：标签「DPI」+ CreateInputField（120×32、limit 8、ContentType.IntegerNumber）+ 步进按钮「−」「＋」（各 36×32，CreateButton）。
- 灵敏度行：标签「游戏灵敏度」+ CreateInputField（120×32、limit 12、ContentType.DecimalNumber）+ 步进「−」「＋」。
- cm/360 大数字：CreateNumber（FontBigNumber 40、Accent、MidlineLeft），文案 = 现版 UpdateCmText 逻辑（双解析成功 "{cm:F2} cm/360"，否则「输入无效」）。
- 「应用灵敏度」按钮 200×40：语义与现版逐字一致（双解析均成功才写回 settings.dpi/sensitivity + _look.SetSensitivity）。
- 步进语义（设计师拍板）：DPI ±100（下限 100）；灵敏度 ±0.05（下限 0.05，ToString 去尾零用 "0.####"）。步进只改输入缓冲与 cm 预览，**不自动提交**（提交仍走应用按钮，保持现版语义）。

**B 准心（右上）**
- 样式分段：十字/点/圆环（CreateSegmented 宽 260 高 36），映射 cross/dot/circle。
- 色块行：CreateSwatchRow（6 色、32×32、gap 12），色板与现版 SwatchHex 逐字一致。
- 臂长滑块：CreateSlider（2..12、宽 220）+ 数值标签「臂长 {size}」（整数，四舍五入后与现值不同才应用，同现版）。
- 预览区：右侧 140×140 子面板（CreatePanel accentBar=false）内 CrosshairPreview（Stretch 内缩 10）；任何准心变更同帧 SetSettings。
- 变更即时 ApplyCrosshair（现版语义）。

**C 靶子颜色（左下）**
- 色块行：CreateSwatchRow（6 色、32×32、gap 12）。
- 预览球：80×80 Image，圆形 Sprite 构建期一次性生成（64×64 Texture2D 逐像素判距 ≤32 白色否则透明 → Sprite.Create，静态缓存）；color=当前靶色。
- 标签「对局中靶子颜色即时生效」FontHint TextSecondary。
- 点击色块：settings.target.color=SwatchHex[i] + _spawner.SetTargetColor + 预览球变色（现版语义）。

**D 画面（右下）**
- FOV 滑块：CreateSlider（70..130、宽 280）+ 标签「FOV {fov:F0}」；值变化（!Mathf.Approximately）才写 settings.fov + _look.SetHorizontalFov + 标签（现版语义）。
- 垂直同步：CreateToggle（「垂直同步」），变化才写 settings.video.vSync + _perf.SetVSync。
- 帧率上限分段：不限/240/360/600（CreateSegmented 宽 320 高 36），映射 0/240/360/600；变化才写 settings.video.fpsCap + _perf.SetFpsCap（值集合与现版 NextFpsCap 循环一致，呈现改分段）。

**恢复默认（每面板）**：以 `new AppSettings()` 的对应字段为默认值（构建期缓存一个默认实例）：
- A：dpi=800、sensitivity=1、gameProfile="cs2"（并按 SelectGame 语义同步推荐 FOV）；
- B：crosshair 整体默认；C：target.color 默认；D：fov=106、fpsCap=0、vSync=false。
恢复后：立即 ApplyAll 对应项 + 同步全部控件状态 + 刷新琥珀点。

**琥珀点判定**：面板内任一字段 != 默认值 → enabled。只在变更事件回调里重算（布尔比较），**不进 Update**。

## 7. 语义不变式（审查逐项核对）

1. IsOpen/Open/Close 公开语义不变；Open = 重载磁盘设置 + InitBuffers + ApplyAll + **同步全部控件到加载值**（分段 SetSelected/滑块 SetValueWithoutNotify/输入框 text/色块 SetSelected/Toggle SetIsOnWithoutNotify）。
2. Start：FindObjectOfType 四引用 + 加载设置 + InitBuffers，**不应用**；首帧 Update `_startupApplied` 应用（时序坑保留，注释保留）。
3. ApplyAll 链路与 null 守卫逐字保留（look/crosshair/spawner/perf）。
4. 保存并返回 = PersistenceService.Save + Close；取消 = 回读磁盘 + InitBuffers + ApplyAll + 同步控件 + Close。
5. SelectGame 语义保留：切游戏 → 推荐 FOV + cm 预览刷新 + FOV 控件同步。
6. 滑块/开关回调内字符串只在值实际变化时构建；Update 逐帧仅布尔比较 + canvas.enabled 切换（=IsOpen）。
7. 不碰光标；不新增轮询；OnDestroy 清理自建 Canvas/EventSystem。
8. 删尽 OnGUI/GUIStyle；类名/命名空间不变（SceneSetup AddComponent 依赖）。
9. 控件同步用 SetValueWithoutNotify/SetIsOnWithoutNotify，防止 Open/恢复默认时回调风暴。

## 8. 纪律

- 语法引号一律 ASCII 直引号；注释中文。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/batchmode/测试（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 9. 交付报告

改动文件清单、关键实现点、语义不变式自查（§7 逐条）、契约符合性确认、遇到的问题（如有）。