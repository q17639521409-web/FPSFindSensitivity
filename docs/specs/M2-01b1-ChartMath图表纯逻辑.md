# M2-01b1 ChartMath 图表纯逻辑（Pure + 单测）

> 批次 G 第 2/4 份（G1）。并行任务：G0 字体烘焙、G2 结算页 uGUI、M1-15 轮次重置。
> 跨任务 API 契约逐字固定：G2 与后续批 I（区间标尺）都按本契约编码，签名偏差会导致整体编译失败。

## 1. 目标

为结算页六维雷达图、分项条形图、查找 Done 区间标尺提供归一化/刻度纯逻辑（UI_OPTIMIZATION_PLAN §5.3/§5.4）。全部静态方法、可单测、零引擎依赖。

## 2. 开工前必读

1. 本任务书（API 契约与测试锚点逐字固定）
2. docs/ARCHITECTURE.md §1（依赖规则）、§6（性能红线）
3. docs/CONVENTIONS.md
4. FPSFindSensitivity/Assets/_Project/Scripts/Pure/SessionResult.cs（struct 字段）
5. 写法范本：Scripts/Pure/TaskScoring.cs；测试范本：Tests/EditMode/ 下任一文件（断言风格保持一致）

## 3. 文件所有权（互斥，越界即违规）

只允许新增两个文件（相对 FPSFindSensitivity/Assets/_Project/）：
- Scripts/Pure/ChartMath.cs
- Tests/EditMode/ChartMathTests.cs

不得改动任何其他文件。

## 4. API 契约（逐字固定）

命名空间 FPSFind.Pure，静态类 ChartMath，禁止 UnityEngine/UnityEditor 引用，不用 LINQ：

```csharp
/// <summary>图表归一化与刻度纯逻辑（M2-01b1）：雷达六维/条形归一化/区间标尺刻度。</summary>
public static class ChartMath
{
    /// <summary>雷达轴数。</summary>
    public const int RadarAxisCount = 6;

    /// <summary>
    /// 六维归一化填充 output[0..5]，每轴 clamp [0,1]。轴序与公式：
    /// 0 命中率 = Accuracy；
    /// 1 速度 = Hits / DurationSeconds * 60 / 120（DurationSeconds<=0 时该轴 0）；
    /// 2 稳定 = 1 - OvershootRate / 0.5；
    /// 3 到位 = 1 - UndershootRate / 0.5；
    /// 4 落点 = 1 - MeanHitOffset；
    /// 5 到位时间 = (1500 - AvgTimeToHitMs) / 1200。
    /// output 为 null 或长度 < 6：直接 return，不抛异常。
    /// </summary>
    public static void RadarValues(SessionResult r, float[] output);

    /// <summary>
    /// 条形归一化：output[i] = scores[i] / max(scores[0..count])，clamp [0,1]。
    /// scores/output 为 null、count<=0、count 超过任一数组长度：直接 return。
    /// max<=0：output[0..count] 全填 0。
    /// </summary>
    public static void BarFractions(float[] scores, int count, float[] output);

    /// <summary>
    /// 区间标尺刻度（nice-number 算法），返回刻度数（<=9），写入 ticks[0..count)。
    /// ticks 为 null 或长度 < 9、low/high 为 NaN：返回 0。
    /// low >= high：返回 1，ticks[0] = low。
    /// 算法：step = NiceNumber((high-low)/5, round=true)；
    /// start = Floor(low/step)*step；end = Ceiling(high/step)*step；
    /// count = Round((end-start)/step)+1；若 count>9 则 step*=2 重算（至多 8 次）；
    /// ticks[i] = start + i*step。
    /// NiceNumber(x, round)：exp=Floor(Log10(x))，f=x/10^exp；
    /// round 时 f<1.5→1、f<3→2、f<7→5、否则 10；返回 nf*10^exp。
    /// </summary>
    public static int IntervalTicks(double low, double high, double[] ticks);
}
```

实现注意：SessionResult 是 struct（无 null）；浮点用 double 计算、输出转 float；Math.Round 用默认 MidpointRounding.ToEven 即可；守卫齐全不抛异常（NaN 输入返回 0）。

## 5. 测试锚点（≥14 个用例，期望值精确，浮点容差 1e-6）

RadarValues（构造 SessionResult：Accuracy=0.8, Hits=96, Shots=120, DurationSeconds=60, OvershootRate=0.3, UndershootRate=0.1, MeanHitOffset=0.2, AvgTimeToHitMs=450）：
1. 六轴依次 = 0.8 / 0.8 / 0.4 / 0.8 / 0.8 / 0.875。
2. default(SessionResult)：轴 0=0、轴 1=0（时长 0）、轴 2=1、轴 3=1、轴 4=1、轴 5=1（1500/1200 clamp）。
3. OvershootRate=0.8 → 轴 2=0（负值 clamp）；UndershootRate=0.9 → 轴 3=0。
4. AvgTimeToHitMs=200 → 轴 5=1；AvgTimeToHitMs=2000 → 轴 5=0。
5. DurationSeconds=0、Hits=50 → 轴 1=0。
6. output=null 与 output 长度 5：不抛异常。

BarFractions：
7. [320,240,160,80] count=4 → [1, 0.75, 0.5, 0.25]。
8. 全 0 → 全 0；count=0 → 不写不抛。
9. scores=null / output=null / count 超长 → 不抛异常。
10. 最大值在中间（[100,400,200]）→ [0.25, 1, 0.5]。

IntervalTicks（ticks 容量 9）：
11. [44.4, 51.6] → 返回 9，ticks = 44,45,46,47,48,49,50,51,52（step 1）。
12. [46.25, 53.75] → 返回 5，ticks = 46,48,50,52,54（step 2）。
13. [0, 1] → 返回 6，ticks = 0,0.2,0.4,0.6,0.8,1（step 0.2，容差 1e-6）。
14. low==high（48,48）→ 返回 1，ticks[0]=48；low>high 同。
15. NaN 输入 / ticks=null / ticks 长度 8 → 返回 0。
16. 任意合法输入返回 count<=9（可用 [1, 10000] 验证扩 step 守卫）。

## 6. 关键约束

- 语法引号 ASCII 直引号；注释中文。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/batchmode/测试（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 7. 最终回复

改动文件清单、新增测试数量、契约符合性确认（逐方法）、遇到的问题（如有）。