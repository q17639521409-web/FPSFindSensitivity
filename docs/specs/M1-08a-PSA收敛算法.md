# M1-08a PSA 收敛算法（Pure 层，并行批 A）

> 实现者：Deepseek v4.1-flash 子 agent。设计师已定全部设计，只按本 spec 实现，不做设计决策。
> 并行批纪律：本批有多个 agent 同时施工，**只允许动第 5 节清单内的文件**，越界即失败。

## 1. 目标

Pure 层新增 PSA（Perfect Sensitivity Approximation）收敛算法：给定基线灵敏度与模式配置，逐轮给出低/高两个候选值、按用户选择更新基线、收窄 spread、输出最终推荐区间。本任务只做纯算法，不做流程编排（Engine 层 FinderController 属后续 spec）。

## 2. 接口与行为（签名定死）

新文件 `Assets/_Project/Scripts/Pure/PsaEngine.cs`，namespace FPSFind.Pure，块级 namespace，C# 9：

```csharp
/// <summary>PSA 模式配置：轮数与每轮 spread 序列（长度必须等于 RoundCount）。</summary>
public struct PsaSettings
{
    public int RoundCount;
    public float[] Spreads;
}

public static class PsaEngine
{
    /// <summary>快速模式：3 轮，spread 0.50/0.30/0.15，末轮区间 ±7.5%。</summary>
    public static PsaSettings Quick { get; }   // 每次返回新实例（含新数组），防外部篡改

    /// <summary>正常模式：7 轮，spread 0.50/0.50/0.40/0.30/0.20/0.10/0.05，末轮区间 ±2.5%。</summary>
    public static PsaSettings Normal { get; }

    /// <summary>第 roundIndex 轮（0 起）的两个候选 cm/360：low=base*(1-spread)，high=base*(1+spread)。</summary>
    public static void GetCandidates(float baseCmPer360, PsaSettings settings, int roundIndex,
        out float low, out float high);

    /// <summary>用户选定候选后更新基线：nextBase=(base+chosen)/2（ARCHITECTURE §4）。</summary>
    public static float NextBase(float baseCmPer360, float chosenCmPer360);

    /// <summary>最终推荐区间：center*(1±lastSpread/2)，lastSpread=Spreads[RoundCount-1]。</summary>
    public static void GetFinalInterval(float centerCmPer360, PsaSettings settings,
        out float low, out float high);
}
```

守卫（全部抛异常，不静默）：
- `GetCandidates`/`GetFinalInterval`：base/center ≤ 0 → ArgumentOutOfRangeException；settings.Spreads 为 null → ArgumentNullException；Spreads.Length != RoundCount 或 RoundCount ≤ 0 → ArgumentException。
- `GetCandidates`：roundIndex < 0 或 ≥ RoundCount → ArgumentOutOfRangeException。
- `NextBase`：任一参数 ≤ 0 → ArgumentOutOfRangeException。
- spread 合法范围 (0,1)：构造配置时不校验（Quick/Normal 内置合法），但 GetCandidates/GetFinalInterval 用到的 spread ≤ 0 或 ≥ 1 → ArgumentException。

## 3. 测试（新文件 Tests/EditMode/PsaEngineTests.cs，≥10 例）

锚点（容差 1e-4，float 用 Assert.AreEqual(expected, actual, 1e-4f)）：
1. Quick：RoundCount=3，Spreads={0.50, 0.30, 0.15}。
2. Normal：RoundCount=7，Spreads={0.50, 0.50, 0.40, 0.30, 0.20, 0.10, 0.05}。
3. GetCandidates(50, Quick, 0) → low=25, high=75。
4. GetCandidates(50, Normal, 6) → low=47.5, high=52.5。
5. NextBase(50, 75) → 62.5。
6. GetFinalInterval(50, Quick) → 46.25 / 53.75（±7.5% = 0.15/2）。（前置修订：原锚点 48.125/51.875 系设计师算错，batchmode 失败后核实修正；实现公式本身正确。）
7. GetFinalInterval(50, Normal) → 48.75 / 51.25（±2.5%）。
8. 全流程模拟：base=50，Normal 7 轮每轮都选 high，逐轮 NextBase；末轮 base≈127.6365（=50×∏(1+s/2)，容差 0.01），GetFinalInterval 宽度/base = 0.05（即 ±2.5%，容差 1e-4）。（前置修订：原锚点 92.857 系设计师算错，实现者上报后核实修正。）
9. Quick/Normal 属性返回独立实例：修改一次返回的 Spreads 不影响下次返回。
10. 非法参数 ≥4 例：base=0、roundIndex 越界、Spreads=null、长度不匹配、NextBase 参数 0。

## 4. 性能与规范

- 纯静态算法，无状态；GetCandidates/NextBase/GetFinalInterval 零分配（out 参数，不 new 数组）。
- Quick/Normal 属性每次新建数组是允许的（每轮调用次数极少，非热路径）。
- 禁 UnityEngine；命名/注释风格照 docs/CONVENTIONS.md；公开成员必须有 XML 注释。

## 5. 文件所有权（本批并行，越界即失败）

允许新建：
- Assets/_Project/Scripts/Pure/PsaEngine.cs
- Assets/_Project/Tests/EditMode/PsaEngineTests.cs

允许修改：无。**任何既有文件都不许动**（含 asmdef、其他测试、docs）。

## 6. 禁止事项

- 不 git commit（设计师统一提交）；不改 docs/、PLAN.md、规则文件、SampleScene。
- 不启动编辑器 GUI、不模拟物理输入、不杀进程；写改删只在工作区内。
- 不新增包；不做 Engine 层流程编排/UI/持久化。
- spec 歧义停下报告，不猜。

## 7. 完成报告

改动文件清单、自检结果（公式/守卫/零分配符合性）、未尽事项。测试由设计师执行，不用跑编辑器。