# M2-01d3 查找页四态 uGUI + 区间标尺 + 文案扩展（批 I）

> 批次 I（M2-01d 设置+查找）第 3/3 份。并行任务：M2-01d1（UiKit 扩展）、M2-01d2（设置页）。
> 跨任务 API 契约逐字固定，签名偏差会导致整体编译失败。

## 1. 目标

FinderPage 从 OnGUI 重写为 uGUI（GraphiteAmber 战术仪表风），四态语义不变：
- **Testing**：顶部横幅（轮次圆点进度 + 正在测试档位）；不画全屏背景，准心/HUD 照常。
- **WaitingContinue**：全屏暂停（用户要求保留）；下一档灵敏度 56px 大数字 + 基线对照 + 「点击鼠标继续」脉冲提示 + 放弃按钮；点击任意处继续（0.3s 防误触 Engine 守卫不变）。
- **Compare**：左右双面板 + **中央逐指标差值条**（优的一侧琥珀着色 + 差值数字）+ 选档大按钮。
- **Done**：**区间标尺 IntervalRuler**（刻度轴 + 琥珀区间带 + 中心刻度 + 当前灵敏度标记）+ 中心值大数字 + CS2/Valorant 换算面板 + 保存（主按钮）/放弃。

文案构建全部下沉 Pure FinderPrompts（可单测），UI 只在状态键变化时调用一次。

## 2. 开工前必读

1. 本任务书（API 契约/布局常量/语义不变式/测试锚点逐字固定）
2. docs/UI_OPTIMIZATION_PLAN.md §4/§5.4；docs/ARCHITECTURE.md §1/§6/§7；docs/CONVENTIONS.md
3. FPSFindSensitivity/Assets/_Project/Scripts/UI/FinderPage.cs（重写对象，先通读：四态文案/按钮动作/防误触语义全部保留）
4. Scripts/Engine/FinderController.cs（只读：State/RoundIndex/RoundCount/TestingHighPhase/CurrentLow/CurrentHigh/NextRoundCmPer360/BaseCmPer360/Dpi/ResultLow/ResultHigh/FinalLow/FinalHigh/Choose/ContinueNextRound/SaveAndExit/Cancel）
5. Scripts/Pure/FinderPrompts.cs（扩展对象，既有三成员一律不动）、ChartMath.cs（IntervalTicks 只读）、SessionResult.cs、GameProfiles.cs
6. 写法范本：Scripts/UI/HomePage.cs（Awake 构建/Update 守卫/OnDestroy）、Scripts/UI/Charts/BarChart.cs（MaskableGraphic AddQuad 零分配模式）
7. Tests/EditMode/FinderPromptsTests.cs（追加测试，既有 12 个一律不动）

## 3. 文件所有权（互斥，越界即违规）

只允许改/增四个文件（相对 FPSFindSensitivity/Assets/_Project/）：
- 重写 Scripts/UI/FinderPage.cs
- 新增 Scripts/UI/Charts/IntervalRuler.cs
- 改 Scripts/Pure/FinderPrompts.cs（仅追加 §4 新成员）
- 改 Tests/EditMode/FinderPromptsTests.cs（仅追加新测试）

不得改 UiKit/UiTheme/HomePage/其他页面/Engine/Editor/其他 Pure/其他测试/docs/asmdef。
SceneSetup 已挂 FinderPage，无场景改动。

## 4. FinderPrompts 扩展契约（Pure，逐字固定）

既有 ContinueHint / WaitingTitle / NextRoundLine 一律不动。追加：

```csharp
/// <summary>Compare 提示（常量）。</summary>
public const string CompareHint = "凭手感为主，数据为辅：哪一档打得更舒服？";

/// <summary>五指标标签（序：得分/命中率/平均到位/过冲/欠冲）。</summary>
public static readonly string[] MetricLabels = { "得分", "命中率", "平均到位", "过冲", "欠冲" };

/// <summary>Testing 横幅（与现版文案逐字一致）。</summary>
public static string TestingBanner(int roundIndex, int roundCount, bool highPhase, float cmPer360);
// => $"灵敏度查找 · 第{roundIndex + 1}/{roundCount}轮 · 正在测试{(highPhase ? "高档" : "低档")} {cmPer360:F1} cm/360"

/// <summary>Compare 标题（与现版逐字一致）。</summary>
public static string CompareTitle(int roundIndex, int roundCount);
// => $"第 {roundIndex + 1}/{roundCount} 轮对比 · 选更好的一档"

/// <summary>档位面板头。</summary>
public static string TierHeader(bool isHigh, float cmPer360);
// => $"{(isHigh ? "高档" : "低档")} {cmPer360:F1} cm/360"

/// <summary>Done 区间行。</summary>
public static string DoneRange(float low, float high);
// => $"{low:F1} ~ {high:F1} cm/360"

/// <summary>Done 中心提示。</summary>
public static string DoneCenter(float center);
// => $"中心 {center:F1} cm/360 · 在区间内按手感微调"

/// <summary>游戏换算行。game 显示名：cs2→CS2、valorant→Valorant、其余原样。
/// 不支持的游戏（GameProfiles.IsSupported=false）→ "{显示名} ≈ —"，不抛异常。</summary>
public static string GameSensitivityText(string game, float dpi, float center);
// 支持时 => $"{显示名} ≈ {GameProfiles.ToGameSensitivity(game, dpi, center):F3}"

/// <summary>暂停面板档位说明。</summary>
public static string WaitingCaption(bool isHigh);
// => isHigh ? "下一轮 · 高档" : "下一轮 · 低档"

/// <summary>暂停面板基线行。</summary>
public static string WaitingBaseline(float baseCm);
// => $"基线 {baseCm:F1} cm/360"

/// <summary>单指标值文案（序同 MetricLabels）。index 越界 → "—"。
/// 0: Score.ToString("F0")；1: Accuracy.ToString("P0")；2: AvgTimeToHitMs.ToString("F0") + " ms"；
/// 3: OvershootRate.ToString("P0")；4: UndershootRate.ToString("P0")。</summary>
public static string MetricValue(SessionResult r, int index);

/// <summary>差值绝对值文案（单位同 MetricValue；差为 0 → "0"；index 越界 → "—"）。</summary>
public static string CompareDiffText(SessionResult low, SessionResult high, int index);
// 0: |high.Score-low.Score| F0；1: |ΔAccuracy| P0；2: |ΔAvgTimeToHitMs| F0 + " ms"；3/4: |Δ率| P0

/// <summary>五指标归一化差值填充 output[0..4]，clamp [-1,1]，**正=高档更优**。
/// output null/长度&lt;5 → return。方向：得分/命中率 = high-low；到位时间/过冲/欠冲 = low-high（越低越好）。
/// denom = max(|low值|, |high值|)；denom&lt;=0 或 raw/denom 为 NaN → 0。</summary>
public static void CompareDiffs(SessionResult low, SessionResult high, float[] output);
```

Pure 纪律：禁 UnityEngine/UnityEditor、禁 LINQ、null 安全、只读不改入参。

## 5. IntervalRuler（新增，MaskableGraphic）

命名空间 FPSFind.UI：

```csharp
/// <summary>区间标尺（Done 态）：刻度轴 + 琥珀区间带 [low,high] + 中心刻度 + 当前灵敏度三角标记。
/// SetData 仅状态进入时调用一次；OnPopulateMesh 零堆分配。</summary>
public class IntervalRuler : UnityEngine.UI.MaskableGraphic
{
    public void SetData(double low, double high, double center, double current);
}
```

实现要点：
- 预分配 `double[9] _ticks` + `float[9] _tickX`；SetData 调 `ChartMath.IntervalTicks(low, high, _ticks)` 得 count；count&lt;=0（NaN 等）→ `_valid=false`、隐藏全部标签、SetVerticesDirty 后画空。
- 轴范围：axisMin=ticks[0]、axisMax=ticks[count-1]；step = count&gt;1 ? ticks[1]-ticks[0] : 1.0；current &lt; axisMin → axisMin = current - step；current &gt; axisMax → axisMax = current + step。值→像素线性映射，SetData 算好存入预分配字段（_bandMinX/_bandMaxX/_centerX/_currentX/_axisY），OnPopulateMesh 只读。
- 几何（rect 局部坐标）：轴线 y=rect.yMin+height*0.45、高 2、Border 色；区间带 [bandMin,bandMax]×[axisY-16,axisY+16] IntervalBand 色；每刻度竖线 2×10（axisY-10..axisY）TextSecondary；中心标记 3×32 跨轴线 Accent；当前标记倒三角（顶点 axisY+4、底边 axisY+16、宽 12）TextSecondary（AddTriangle 三顶点）。
- 标签池（首次 SetData 懒创建，之后复用）：9 个刻度标签（UiTheme.NumberFont 14、TextSecondary，轴下 34px，文本 = step&gt;=1 ? "F0" : "F1"，超出 count 的 SetActive(false)）+ 中心标签（UiTheme.Font 16、Accent，"中心 {center:F1}"，轴上 44px）+ 当前标签（UiTheme.Font 14、TextSecondary，"当前 {current:F1}"，轴上 22px）。创建前调用方已 EnsureFont/EnsureNumberFont。
- AddQuad 模式照抄 BarChart（UIVertex.simpleVert、左下→左上→右上→右下、两三角）；raycastTarget=false。

## 6. FinderPage uGUI 布局（常量逐字固定）

Canvas：`UiKit.CreateCanvas("FinderCanvas", 15)` + EnsureEventSystem；Awake 一次性构建四态根节点（初始全 SetActive(false)），canvas.enabled=false。

### 6.1 TestingRoot（无全屏背景）
- 横幅面板：CreatePanel 760×56、anchor/pivot=(0.5,1)、anchoredPosition=(0,-12)、accentBar=true。
- 轮次圆点：预建 7 个 12×12 Image（gap 8、左内缩 20、垂直居中）；Rebuild 时 i&lt;RoundIndex→TextSecondary（已完成）、i==RoundIndex→Accent（当前）、i&gt;RoundIndex→PanelPressed（未到）、i&gt;=RoundCount→SetActive(false)。
- 横幅文本：TestingBanner（FontBody、TextPrimary、MidlineLeft、圆点右侧）。
- 全部 raycastTarget=false（不影响射击输入）。

### 6.2 WaitingRoot（全屏暂停）
- 全屏背景：静态只读 `new Color(UiTheme.Background.r, UiTheme.Background.g, UiTheme.Background.b, 0.92f)`，Stretch。
- **全屏继续按钮**：Image alpha=0、raycastTarget=true、Button transition=None、onClick→`_finder.ContinueNextRound()`（0.3s 防误触 Engine 守卫）。
- 内容列 620 居中（全 raycastTarget=false）：标题 WaitingTitle（FontTitle）→ 说明 WaitingCaption（FontBody、TextSecondary）→ 大数字 `{NextRoundCmPer360:F1}`（NumberFont FontBig 56、Accent）→ 单位「cm/360」（FontHint、TextSecondary）→ 基线 WaitingBaseline（FontBody、TextSecondary）→ ContinueHint（FontBody、Accent，**Update 脉冲透明度**）。
- 「放弃查找」按钮 200×40 → Cancel；**兄弟序最后**（压在继续按钮之上，射线优先命中）。
- 脉冲：Update 仅 WaitingContinue 态执行 `alpha = 0.55 + 0.45*Mathf.PingPong(Time.time*1.5f, 1f)` 赋给 hint TMP.color（Color struct 赋值零分配，0.75Hz 光敏安全）。

### 6.3 CompareRoot（全屏）
- 背景同 6.2；标题 CompareTitle（FontTitle）顶部。
- 内容行宽 960：低档面板 380×340（中心 x=-290）/ 中央差值列 160（x=0）/ 高档面板 380×340（x=+290）。
- 面板：头 TierHeader（fontSize 20、TextPrimary、48 高）+ 5 行（行高 52）：标签 MetricLabels[i]（FontBody、TextSecondary、左）+ 值 MetricValue（NumberFont 22、右）。
- 中央差值列 5 行对齐面板行：轨道 140×8（PanelPressed）+ 中心刻 2×12（Border）+ 琥珀填充 Image（宽=|frac|*70，frac&gt;0 向右、&lt;0 向左，anchor 中心）+ 差值文本 CompareDiffText（NumberFont 14、TextSecondary、轨道下）。
- 值着色：frac&gt;0 → 高档值 Accent / 低档值 TextPrimary；frac&lt;0 反之；==0 双方 TextPrimary。
- 提示 CompareHint（FontHint、TextSecondary）；按钮「低档更好」/「高档更好」220×48 → Choose(true)/Choose(false)。

### 6.4 DoneRoot（全屏）
- 背景同 6.2；标题「查找完成」（const、FontTitle）。
- 标尺面板 960×190（accentBar=true）内 IntervalRuler（Stretch 内缩 30）；Rebuild 进 Done 时 `SetData(FinalLow, FinalHigh, BaseCmPer360, BaseCmPer360)`（当前=中心，保存前尚未应用）。
- 中心大数字 `{BaseCmPer360:F1}`（NumberFont FontBig、Accent）+ DoneRange（FontBody、TextPrimary）+ DoneCenter（FontHint、TextSecondary）。
- 换算行：两迷你面板 300×70，GameSensitivityText("cs2"/"valorant", Dpi, BaseCmPer360)（FontBody）。
- 按钮「保存为我的灵敏度」260×48（**StylePrimary**）→ SaveAndExit；「放弃结果」200×48 → Cancel。

### 6.5 Update 门控（零 GC）

```
bool active = _finder != null && _finder.IsActive;
active 变化 → canvas.enabled = active；失活时 _built=false
!active → return
状态键 (State, RoundIndex, TestingHighPhase) 任一变化 → Rebuild：
    四根节点互斥 SetActive + 该态文案/控件一次性构建（字符串分配只在此处）
WaitingContinue 态 → hint 脉冲（仅 Color 赋值）
其余帧：仅布尔/枚举/整数比较
```

## 7. 语义不变式（审查逐项核对）

1. 四态按钮动作逐字保留：Choose(true/false)、ContinueNextRound、SaveAndExit、Cancel。
2. 0.3s 防误触不动（Engine 守卫）；点击任意处继续=全屏透明按钮；放弃按钮射线优先。
3. Testing 不画全屏背景、无射线目标（射击/准心/HUD 不受影响）。
4. 不碰光标（Engine 负责锁/解锁）；不新增输入轮询。
5. 字符串只在状态键变化时构建；Update 逐帧零 new/零拼接/零 LINQ。
6. 删尽 OnGUI/GUIStyle；类名/命名空间不变；OnDestroy 清理自建 Canvas/EventSystem。
7. FinderPrompts 既有三成员与既有 12 个单测一律不动。

## 8. 单测锚点（≥12 个新增，浮点容差 1e-6）

百分比文案期望值用与产物相同的 `ToString("P0")` 表达式构建（避免 culture 差异，沿用 ResultPanels 测试惯例）；其余逐字精确：

1. TestingBanner(1, 7, true, 55.8f) == "灵敏度查找 · 第2/7轮 · 正在测试高档 55.8 cm/360"
2. TestingBanner(0, 3, false, 48.2f) == "灵敏度查找 · 第1/3轮 · 正在测试低档 48.2 cm/360"
3. CompareTitle(0, 3) == "第 1/3 轮对比 · 选更好的一档"
4. TierHeader(false, 46.2f) == "低档 46.2 cm/360"；TierHeader(true, 53.8f) == "高档 53.8 cm/360"
5. DoneRange(44.4f, 51.6f) == "44.4 ~ 51.6 cm/360"
6. DoneCenter(48.0f) == "中心 48.0 cm/360 · 在区间内按手感微调"
7. GameSensitivityText("cs2", 800f, 51.95f) == "CS2 ≈ 1.000"
8. GameSensitivityText("valorant", 800f, 46.66f) == "Valorant ≈ 0.350"
9. GameSensitivityText("apex", 800f, 50f) == "apex ≈ —"（不抛异常）
10. WaitingCaption(true) == "下一轮 · 高档"；WaitingCaption(false) == "下一轮 · 低档"；WaitingBaseline(51.9f) == "基线 51.9 cm/360"
11. MetricValue：Score=123.6 → "124"；AvgTimeToHitMs=450.4 index2 → "450 ms"；index 5/-1 → "—"；Accuracy=0.8 index1 == (0.8).ToString("P0")
12. CompareDiffs：low(Score=100, Accuracy=0.8, Time=500, Over=0.3, Under=0.1) vs high(Score=120, Accuracy=0.6, Time=400, Over=0.1, Under=0.3) → [0]=20/120、[1]=-0.25、[2]=0.2、[3]=0.2/0.3、[4]=-0.2/0.3
13. CompareDiffs 全零输入 → 全 0；output null/长度 4 → 不抛异常
14. CompareDiffText：上述 low/high index0 == "20"、index2 == "100 ms"、相等输入 == "0"、index 越界 == "—"
15. MetricLabels 长度 5 且逐字；CompareHint 逐字

## 9. 纪律

- 语法引号一律 ASCII 直引号；注释中文。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/batchmode/测试（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 10. 交付报告

改动文件清单、新增测试数量、契约符合性确认（FinderPrompts 逐方法/IntervalRuler/UiKit 引用）、语义不变式自查（§7 逐条）、遇到的问题（如有）。