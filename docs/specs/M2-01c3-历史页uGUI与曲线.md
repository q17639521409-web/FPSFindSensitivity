# M2-01c3 历史页 uGUI + 收敛曲线（批 H 第 3/3 份）

> 并行任务：M2-01c1（UiKit）、M2-01c2（HudBar）。跨任务契约逐字固定。
> 目标设计见 docs/UI_OPTIMIZATION_PLAN.md §5.5（历史页）。

## 1. 目标

1. Pure：HistoryAnalysis 新增 RecentSeries（近 N 局序列，供曲线）+ HistoryPoint struct + EditMode 单测。
2. UI：HistoryPage 从 OnGUI 重写为 uGUI（三统计面板保留 + 双曲线面板 + 记录列表面板 + 返回按钮），功能语义与现版完全一致。
3. 新增 LineChart 自定义 MaskableGraphic（折线 + 区间带 + 均值虚线）。

## 2. 开工前必读

1. 本任务书（API 契约与测试锚点逐字固定）
2. docs/UI_OPTIMIZATION_PLAN.md §4 全局规范、§5.5；docs/ARCHITECTURE.md §1/§6/§7；docs/CONVENTIONS.md
3. FPSFindSensitivity/Assets/_Project/Scripts/Pure/HistoryAnalysis.cs（扩展对象，既有七方法一律不动）
4. FPSFindSensitivity/Assets/_Project/Scripts/Pure/DataModels.cs（SessionRecord 字段，只读）
5. FPSFindSensitivity/Assets/_Project/Scripts/UI/HistoryPage.cs（重写对象，先通读：Open 文案逻辑/守卫语义全部保留）
6. 写法范本：Scripts/UI/HomePage.cs（Awake 构建/Update 布尔守卫/OnDestroy 清理）、Scripts/UI/Charts/BarChart.cs（MaskableGraphic 预分配缓冲/OnPopulateMesh 零分配写法）
7. Tests/EditMode/HistoryAnalysisTests.cs（追加测试，既有 21 个一律不动）

## 3. 文件所有权（互斥，越界即违规）

只允许改/增四个文件（相对 FPSFindSensitivity/Assets/_Project/）：
- 改 Scripts/Pure/HistoryAnalysis.cs（仅追加 HistoryPoint struct 与 RecentSeries 方法）
- 改 Tests/EditMode/HistoryAnalysisTests.cs（仅追加新测试）
- 重写 Scripts/UI/HistoryPage.cs
- 新增 Scripts/UI/Charts/LineChart.cs

不得改 UiTheme/HomePage/ResultsPage/Engine/Editor/其他 Pure/其他测试/docs/asmdef。SceneSetup 已挂 HistoryPage，无场景改动。

## 4. 跨任务契约（并行 agent 正在实现，按契约编码，不得自行实现、不得更改签名）

FPSFind.UI.UiKit（M2-01c1，签名见其 spec §4）：CreateRect / CreateImage / CreateText / CreateNumber / PlaceTop / Stretch / CreatePanel(string,Transform,float,float,bool) / CreateButton(string,Transform,string,float,float,UnityAction) / CreateCanvas(string,int) / EnsureEventSystem()。
编译时若 UiKit 暂缺属并行时序问题，设计师集中处理，你按契约写即可。

## 5. Pure 契约（逐字固定）

HistoryAnalysis.cs 内追加（命名空间 FPSFind.Pure；struct 放类外同文件）：

```csharp
/// <summary>历史曲线单点（RecentSeries 输出；训练局 low/high 为 0）。</summary>
public struct HistoryPoint
{
    /// <summary>查找局=centerCmPer360；训练局=playedCmPer360（0=未知）。</summary>
    public double cmPer360;
    /// <summary>查找局区间下限；训练局 0。</summary>
    public double lowCmPer360;
    /// <summary>查找局区间上限；训练局 0。</summary>
    public double highCmPer360;
    /// <summary>本局命中率（result.Accuracy）。</summary>
    public double accuracy;
    /// <summary>是否查找局（mode 为 quick 或 normal，ordinal 比较）。</summary>
    public bool isFinder;
}
```

HistoryAnalysis 内追加：

```csharp
/// <summary>取尾部最近 n 条有效记录（跳过 null），按最旧→最新写入 output，返回写入数。
/// data/sessions/output 为 null 或 n&lt;1 返回 0；take = min(n, sessions.Count, output.Length)。</summary>
public static int RecentSeries(HistoryData data, int n, HistoryPoint[] output)
```

语义细则：
- 遍历下标 [sessions.Count - take, sessions.Count - 1]；record 为 null 跳过不写入。
- isFinder = record.mode == "quick" || record.mode == "normal"（字符串 == 即 ordinal，零分配）。
- cmPer360 = isFinder ? record.centerCmPer360 : record.playedCmPer360。
- low/high = isFinder ? record.lowCmPer360 / record.highCmPer360 : 0。
- accuracy = record.result.Accuracy。
- 禁 LINQ、禁 UnityEngine；只读不改入参。

### 5.1 单测锚点（≥12 个，追加到 HistoryAnalysisTests.cs，风格与既有一致）

1. null data → 0；2. sessions=null → 0；3. null output → 0；4. n=0 与 n=-1 → 0；5. 空列表 → 0；
6. 3 条记录 n=2 → 返回 2，output[0]=第 2 条、output[1]=第 3 条（最旧→最新）；
7. n 大于总数 → 全取；8. output.Length=1 且 n=5 → 只写 1 条（最新一条）；
9. quick 记录：isFinder=true、cm=center、low/high 原样；10. normal 记录同样 isFinder=true；
11. training 记录：isFinder=false、cm=playedCmPer360、low=high=0；
12. 列表含 null 记录 → 跳过，返回数为有效条数；13. accuracy 逐字等于 result.Accuracy（容差 1e-9）。

## 6. LineChart 契约（新增 Scripts/UI/Charts/LineChart.cs，命名空间 FPSFind.UI）

```csharp
/// <summary>折线图（历史曲线）：主折线 + 可选区间带 + 可选均值虚线；仅 Setter 时 SetVerticesDirty，OnPopulateMesh 零堆分配。</summary>
public class LineChart : MaskableGraphic
{
    public const int Capacity = 30;

    /// <summary>主折线数据（原始值 + Y 轴范围）。count&lt;2 不画线；null 清空。内部归一化 clamp 0..1；max&lt;=min 时按 range=1 处理。
    /// 调用顺序约定：先 SetSeries 再 SetBand/SetAverage（后两者复用本次 min/max）。仅此处与下方 Setter SetVerticesDirty。</summary>
    public void SetSeries(float[] values, int count, float min, float max);

    /// <summary>区间带（与主折线同 X 布局）：lows/highs 逐点上下界，半透明琥珀四边形条带。null 或 count&lt;2 清空带。
    /// 训练局无区间：调用方填 low=high=值（零高度带不可见）。</summary>
    public void SetBand(float[] lows, float[] highs, int count);

    /// <summary>均值参考线（暖灰虚线，6px 实 4px 空）；float.NaN 隐藏。</summary>
    public void SetAverage(float value);
}
```

实现要点（对照 BarChart 写法）：
- 预分配 float[Capacity] 缓冲（values/lows/highs + 归一化缓存），Setter 拷贝，OnPopulateMesh 只读。
- X 均布：x_i = i / (count - 1) * rect.width；Y = rect.height * (1 - 归一化值)（注意 uGUI 顶点 Y 向上，按 BarChart 现有坐标惯例处理）。
- 折线 = 相邻点间 2px 宽四边形条带（法线偏移求垂直方向，纯数学）；颜色 UiTheme.Accent。
- 区间带 = 相邻点间上下界四边形，颜色 UiTheme.IntervalBand。
- 均值虚线 = 水平 1px 四边形分段（6 实 4 空），颜色 UiTheme.TextSecondary。
- 全部经 VertexHelper.AddVert/AddTriangle（UIVertex struct，零堆分配）；raycastTarget=false。
- 守卫齐全不抛异常（null/越界/NaN 按上述语义）。

## 7. HistoryPage uGUI 重写（语义不变式）

### 7.1 必须保留的语义（逐条自查）

1. IsOpen / Open() / Close() 公开语义不变（HomePage 守卫依赖 IsOpen）。
2. Open() 读 history + settings 各一次；三统计面板与 8 行记录的**文案构建逻辑逐字沿用现版**（含模式中文名映射、日期 TryParse、训练局 playedCmPer360、空历史兜底 "—"）。
3. Update 自动关页守卫不变：IsOpen 且（runner 非 Idle 或 finder 活跃）→ Close()。
4. 可见守卫不变：IsOpen 且 runner 存在且 !UiSuppressed 且 State==Idle 且 finder 非活跃且 settings 关闭。
5. 返回按钮动作 = Close()。
6. 删尽 OnGUI/GUIStyle；不碰光标；EventSystem 复用（UiKit.EnsureEventSystem，自建才 OnDestroy 清理）。

### 7.2 构建（Awake 一次性）

- UiTheme.EnsureFont(); UiTheme.EnsureNumberFont(); Canvas = UiKit.CreateCanvas("HistoryCanvas", 10)，初始 enabled=false。
- 中央列宽 1200（锚点居中，PlaceTop 布局）：
  - 标题 "历史成绩"（FontTitle、TextPrimary、Center，高 44）+ 琥珀分隔线（1200×2）。
  - **行 1**：三 UiKit.CreatePanel 389×140（间距 16，水平排布）：累计局数 / 最新推荐区间 / 近期状态。每面板内：标题 FontHint TextSecondary 左上 (16,-10)、大数值 CreateNumber 40px TextPrimary (16,-40)、解读 FontHint TextSecondary (16,-96) 宽 357 自动换行。
  - **行 2**：双曲线面板 592×280（间距 16）：
    - 左 "灵敏度收敛曲线（近 30 局）"、右 "命中率趋势（近 30 局）"（面板标题 FontBody TextPrimary 左上 (16,-10)）。
    - 每面板内：LineChart rect 相对面板左上 (56,-44)、size (520,200)；Y 轴 3 个刻度标签 FontHint TextSecondary 在 x=8、宽 44，分别对齐 chart 顶/中/底（Open 时构建字符串）。
    - 引导文案（点数<2 时显示，Open 时 SetActive）：左 "再打几局，这里会出现你的收敛曲线"、右 "再打几局，这里会出现你的命中率趋势"（FontBody TextSecondary、chart 区居中）。
  - **行 3**：记录面板 1200×292：标题 "最近记录（最多 8 条）" FontBody (16,-10)；表头 y=-44 五列 FontHint TextSecondary：日期 x=16 / 模式 x=200 / 命中率 x=420 / 得分 x=620 / cm/360 x=840；8 行 y=-76-26*i FontHint TextPrimary（复用缓存 string[]）；空列表显示现版 EmptyListText。
  - **返回按钮**：UiKit.CreateButton 200×52 "返回首页"，列底部水平居中。
- 全部文本 raycastTarget=false（UiKit 默认）；仅按钮根接收射线。

### 7.3 Open() 追加曲线数据（IO 与分配只在此处）

预分配字段：HistoryPoint[30] _points、float[30] _cmValues/_bandLow/_bandHigh/_accValues、刻度字符串数组。

1. int n = HistoryAnalysis.RecentSeries(data, 30, _points)。
2. **收敛曲线**：只取 cmPer360>0 的点压入 _cmValues（记 cmCount）；_bandLow/_bandHigh：isFinder 且 low>0 且 high>0 → 原值，否则 low=high=cm 值。
   - cmCount>=2：min/max 取极值后上下各扩 5%；若 max-min<1 → 以中心 ±0.5 展开。SetSeries(_cmValues, cmCount, min, max) → SetBand → SetAverage(float.NaN)。
   - Y 刻度 = max / (max+min)/2 / min，"F1" 格式。
   - cmCount<2 → SetSeries(null,0,0,1) 清空 + 引导文案显示。
3. **命中率趋势**：_accValues[i]=(float)_points[i].accuracy（全部 n 点）；SetSeries(_accValues, n, 0f, 1f)；SetBand(null,null,0)；SetAverage((float)HistoryAnalysis.AverageAccuracy(data, 10))（n>=1 时；n==0 → NaN）。Y 刻度常量 "100%" / "50%" / "0%"。
4. n<2 → 右图引导文案显示。
5. 三面板/记录字符串构建照现版逻辑（§7.1 第 2 条）。

### 7.4 Update（零 GC）

- 自动关页守卫（现版逻辑照搬，仅布尔/枚举比较）。
- visible 守卫结果与上帧不同才切 canvas.enabled（HomePage 模式）。
- 无字符串构建、无 IO、无 new。

## 8. 验收

- 单测：既有 21 个 HistoryAnalysis 测试 + 新增 ≥12 全过（设计师集中跑）。
- 零 GC：Update 仅布尔比较；字符串/IO/图表数据只在 Open。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/测试、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

最终回复：改动文件清单、新增测试数量、契约符合性确认（RecentSeries/LineChart/UiKit 引用逐项）、语义不变式自查（§7.1 逐条）、遇到的问题（如有）。