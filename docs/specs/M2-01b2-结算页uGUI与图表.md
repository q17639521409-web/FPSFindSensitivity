# M2-01b2 结算页 uGUI 重做 + 条形/雷达图表

> 批次 G 第 3/4 份（G2）。并行任务：G0 字体烘焙（UiTheme 扩展）、G1 ChartMath、M1-15 轮次重置。
> 跨任务 API 契约逐字固定（§3），按契约编码，不得自行实现契约成员。

## 1. 目标

ResultsPage 从 OnGUI 重写为 uGUI（GraphiteAmber 战术仪表风，UI_OPTIMIZATION_PLAN §5.3）：
英雄区大得分 count-up + 3×2 指标面板 + 六维雷达图 + 分项条形图 + 建议面板 + 新纪录角标 + 双按钮。
**功能语义与现版完全一致**（§5 不变式清单），只升级呈现层。

## 2. 开工前必读

1. 本任务书（布局常量与契约逐字固定）
2. docs/UI_OPTIMIZATION_PLAN.md §4（全局规范）、§5.3（结算页目标设计）
3. docs/ARCHITECTURE.md §6 性能红线、§7 面板分区；docs/CONVENTIONS.md
4. FPSFindSensitivity/Assets/_Project/Scripts/UI/ResultsPage.cs（重写对象，先通读：守卫/文案来源/按钮动作全部保留）
5. FPSFindSensitivity/Assets/_Project/Scripts/UI/HomePage.cs（uGUI 写法范本：Awake 自建 Canvas/EventSystem 复用/CanvasScaler/固定 anchoredPosition/Update 布尔守卫/OnDestroy 清理）
6. Scripts/Pure/ResultPanels.cs、ResultAdvisor.cs、HistoryAnalysis.cs（只读，文案与统计来源）

## 3. 文件所有权与跨任务契约

只允许改/增三个文件（相对 FPSFindSensitivity/Assets/_Project/）：
- 重写 Scripts/UI/ResultsPage.cs
- 新增 Scripts/UI/Charts/BarChart.cs
- 新增 Scripts/UI/Charts/RadarChart.cs

不得改 UiTheme/HomePage/Engine/Pure/Editor/测试/docs/asmdef（UI asmdef 已引用 Unity.TextMeshPro；UnityEngine.UI 与 HomePage 同程序集可用；Charts 子目录自动归 FPSFind.UI asmdef）。

**G0 契约（UiTheme，并行实现中，签名固定）**：
- 既有：Background/Panel/PanelHover/PanelPressed/Accent/TextPrimary/TextSecondary/Border（Color）、FontTitle 34/FontSubtitle 16/FontBody 18/FontHint 14/FontBigNumber 40/Spacing 16/ButtonHeight 52/AccentBarWidth 4（float）、Font（TMP_FontAsset）、EnsureFont()
- 新增：HitGreen/MissRed/IntervalBand（Color）、FontBig 56/FontHero 72（float）、NumberFont（TMP_FontAsset）、EnsureNumberFont()

**G1 契约（FPSFind.Pure.ChartMath，并行实现中，签名固定）**：
- `void RadarValues(SessionResult r, float[] output)`：六轴 clamp[0,1]，轴序 命中/速度/稳定/到位/落点/到位时间
- `void BarFractions(float[] scores, int count, float[] output)`：÷最大段得分，clamp[0,1]

**既有 Pure/Engine API（已存在，直接用）**：
- `ResultPanels.Build(SessionResult)` → RoundPanelSet：.Score/.Accuracy/.Speed/.Overshoot/.Undershoot/.Offset，各 MetricPanel {.Title,.Value,.Hint}（Value 全 ASCII，可用 NumberFont）
- `ResultAdvisor.BuildRound(SessionResult, SessionResult[], int, string[])` → AdviceBlocks：.Suggestion（.SegmentText 本版不再使用，分项由条形图呈现）
- `HistoryAnalysis.BestScore(HistoryData)` → int
- `PersistenceService.Load<HistoryData>(PersistenceService.HistoryPath)`
- TaskRunner：State/UiSuppressed/Result/SegmentCount/GetSegmentResult(i)/GetSegmentName(i)/CurrentRoundName/Restart()/BackToIdle()

编译时若 G0/G1 新成员暂缺属并行时序问题，设计师集中处理，你按契约写即可。

## 4. 布局（1920×1080 参考分辨率，CanvasScaler 同 HomePage）

内容列宽 **1200**，水平垂直居中。自上而下（间距统一 16）：

| 区块 | 尺寸 | 内容 |
|---|---|---|
| 标题行 | 1200×44 | 左「本轮结算 · {轮名}」FontTitle TextPrimary 左对齐；右「新纪录!」FontBody Accent 右对齐（仅新纪录时启用） |
| 英雄面板 | 1200×130 | Panel 底 + 左侧琥珀刻度条；中央大得分 FontHero(72) NumberFont Accent（count-up）；其下一行「命中 {Accuracy:P1} · {Hits}/{Shots}」FontBody TextSecondary |
| 中部行 | 高 264 | 左 3×2 指标网格：面板 280×126、间距 12（总宽 864）；右雷达面板 320×264（1200−864−16） |
| 分项面板 | 1200×150 | 标题「分项得分」FontSubtitle 左上；4 行：段名（宽 170，FontBody）+ BarChart 条区 + 右侧「{Score} 分 · 命中 {Accuracy:P1}」（宽 200 右对齐，FontHint） |
| 建议面板 | 1200×64 | Panel 底 + 刻度条；_blocks.Suggestion 居中 FontBody Accent |
| 按钮行 | 高 52 | 「再来一局」主按钮（Accent 底 + Background 色字）240×52；「返回首页」次按钮（Panel 底 + TextPrimary 字）240×52；间距 24 居中 |

指标面板内部（沿用 OnGUI 版语义）：标题 FontHint TextSecondary 左上内缩(12,8)；数值 FontBigNumber(40) NumberFont TextPrimary 居中（y+30 起高 50）；解读 FontHint TextSecondary 底部内缩 12、高 36、自动换行。

雷达面板内部：标题「能力图」FontSubtitle 左上；RadarChart 220×220 居中偏下；六轴标签 FontHint TextSecondary 环绕（轴序自顶部顺时针：命中/速度/稳定/到位/落点/时机，角度 90°−60°×i，标签中心距图心约 130）。

总高 44+130+264+150+64+52+16×5 = 784，垂直居中 top=(1080−784)/2。

## 5. 语义不变式（审查逐项核对）

1. **可见性守卫**：仅 `runner.State == TaskState.Finished && !runner.UiSuppressed` 时显示；离开 Finished 或 UiSuppressed 置位 → 隐藏并失效缓存（下局重建）。Update 内仅布尔比较切 canvas.enabled（照 HomePage 模式）。
2. **每局重建一次**：进入可见且未构建时 Rebuild()——读 runner 分段数据、ResultPanels.Build、ResultAdvisor.BuildRound、读一次历史判新纪录、构建全部字符串、SetData 两图表。IO/字符串/集合分配只在此处（非热路径）。
3. **按钮动作**：再来一局 → `_runner.Restart()`；返回首页 → `_runner.BackToIdle()`。按钮用 UnityEngine.UI.Button + onClick（Awake 接线，闭包读字段）。
4. **六面板文案**：Title/Value/Hint 全部来自 ResultPanels.Build，不得自造文案。建议来自 ResultAdvisor.BuildRound().Suggestion。
5. **新纪录判定**：`Result.Score > 0 && Result.Score >= HistoryAnalysis.BestScore(history)`（轮末历史已含本局，>= 即并列或刷新最佳；历史读失败按空处理）。
6. **count-up**：大得分 0→Score 500ms 线性；Update 驱动浮点计时，**仅显示整数值变化时** ToString 赋值；空格或鼠标左键按下立即跳到终值（InputSystem，Mouse.current/Keyboard.current null 守卫）；计数结束后 Update 零字符串操作。
7. **光标**：页面不写任何 Cursor 代码（引擎管）。
8. Canvas sortingOrder **20**（首页 10 之上）；EventSystem 复用（FindObjectOfType 为空才自建 StandaloneInputModule，OnDestroy 只清自建对象）；全部非按钮图形 raycastTarget=false。
9. 删除全部 OnGUI/GUIStyle 代码；类名/命名空间不变（FPSFind.UI.ResultsPage，SceneSetup AddComponent 依赖）。

## 6. 图表组件契约（自定义 MaskableGraphic，零第三方）

### BarChart.cs（FPSFind.UI.Charts 命名空间不要——用 FPSFind.UI，与页面同命名空间）

```csharp
/// <summary>水平条形图（分项得分）：轨道 + 琥珀填充，数据变化才重建网格。</summary>
public class BarChart : UnityEngine.UI.MaskableGraphic
{
    /// <summary>设置归一化占比（0..1）；null/越界守卫；仅此处 SetVerticesDirty。</summary>
    public void SetData(float[] fractions, int count);
    protected override void OnPopulateMesh(VertexHelper vh);
}
```
- 内部预分配 `float[8]` 缓冲 + count；SetData 拷贝后 SetVerticesDirty。
- OnPopulateMesh：vh.Clear()；每行高 = rect.height/count；每行两个 quad：轨道（全宽，色 UiTheme.PanelPressed）+ 填充（宽×fraction，色 UiTheme.Accent），行内上下各留 3px。用 UIVertex（struct，零堆分配）+ vh.AddQuad；禁止 new 数组/List。

### RadarChart.cs

```csharp
/// <summary>六维雷达图：网格环 + 辐条 + 半透明琥珀数据多边形 + 琥珀描边。</summary>
public class RadarChart : UnityEngine.UI.MaskableGraphic
{
    /// <summary>设置六轴归一化值（0..1）；null/长度不足按 0；仅此处 SetVerticesDirty。</summary>
    public void SetData(float[] values);
    protected override void OnPopulateMesh(VertexHelper vh);
}
```
- 内部预分配 `float[6]` + `Vector2[6]`；轴 i 角度 = (90 − 60×i)°，顶点 = 中心 + 方向×半径×值；半径 = min(rect.w, rect.h)/2。
- 网格：0.33/0.66/1.0 三层六边形环 + 6 辐条，细 quad（宽约 1.5px），色 UiTheme.Border；数据：6 三角形扇（色 UiTheme.IntervalBand）+ 边缘细 quad（色 UiTheme.Accent）。
- 细线 quad 私有静态辅助方法（给两端点+宽度+颜色，算垂直方向四顶点）；UIVertex struct 局部零堆分配。

两图表 raycastTarget=false 由页面设置；OnPopulateMesh 内禁止任何堆分配。

## 7. 关键约束（性能红线）

- Update 逐帧：布尔守卫 + count-up 浮点计时，无 new/LINQ/字符串拼接（count-up 整数变化除外，§5.6）。
- 字符串/IO/集合分配只在 Rebuild（每局一次）。
- 语法引号 ASCII 直引号；注释中文。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/batchmode/测试（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 8. 最终回复

改动文件清单、关键实现点、语义不变式自查（§5 逐条）、契约符合性确认、遇到的问题（如有）。