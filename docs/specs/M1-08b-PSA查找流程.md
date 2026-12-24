# M1-08b PSA 查找流程编排（实现任务书）

> 实现者：Deepseek v4.1-flash 子 agent。设计师已完成全部设计决策，你只按本 spec 实现。
> 并行批 B：另有 2 个 agent 同时施工，**只允许动你的所有权文件**，越界整批返工。

## 1. 目标

把已完成的 PSA 纯算法（PsaEngine）接入轮次引擎（TaskRunner），实现产品主线：
以用户当前灵敏度为基线，每轮自动跑"低档/高档"两个候选值（各跑一整轮标准轮 60s），
用户对比成绩后选更好的一档，逐轮收敛，最终输出推荐区间并可保存为当前灵敏度。

流程：首页按钮启动 → Testing(低档轮) → Testing(高档轮) → Compare(用户选) → 下一轮… → Done(区间+保存)。

## 2. 交付物与接口（签名定死，不得更改）

### 2.1 修改 Engine/TaskRunner.cs（仅追加，不改既有逻辑）

在类内追加两个公开成员：

```csharp
/// <summary>整轮结束事件（State 置为 Finished 之后触发；订阅者可能同帧 Restart，触发点必须是 EndSegment 的最后一条语句）。</summary>
public event System.Action RoundFinished;

/// <summary>为 true 时训练结算页/首页隐藏（PSA 查找期间由 FinderController 置位）。</summary>
public bool UiSuppressed { get; set; }
```

EndSegment 末尾（`State = TaskState.Finished;` 之后）追加：`RoundFinished?.Invoke();`
其余任何既有代码一律不动。

### 2.2 新建 Engine/FinderController.cs

```csharp
namespace FPSFind.Engine
{
    public enum FinderState { Inactive, Testing, Compare, Done }

    public class FinderController : MonoBehaviour
    {
        [SerializeField] private TaskRunner _runner;
        [SerializeField] private PlayerLook _look;

        public FinderState State { get; private set; }
        public bool IsActive => State != FinderState.Inactive;
        public bool IsQuick { get; private set; }
        public int RoundIndex { get; private set; }        // 0 起
        public int RoundCount => _settings.RoundCount;
        public bool TestingHighPhase { get; private set; } // Testing 中：false=低档轮 true=高档轮
        public float CurrentLow { get; private set; }
        public float CurrentHigh { get; private set; }
        public float BaseCmPer360 { get; private set; }
        public float Dpi { get; private set; }
        public SessionResult ResultLow { get; private set; }
        public SessionResult ResultHigh { get; private set; }
        public float FinalLow { get; private set; }
        public float FinalHigh { get; private set; }

        public void Start(bool quick);
        public void Choose(bool low);
        public void SaveAndExit();
        public void Cancel();
    }
}
```

私有字段：`PsaSettings _settings; bool _subscribed;`

**行为（逐条照做）：**

- `Start(quick)`：`IsActive` 时直接 return。
  1. `var profile = PersistenceService.Load<UserProfile>(PersistenceService.ProfilePath);`
     `var app = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);`
  2. `Dpi = app.dpi > 0 ? app.dpi : 800;`
     `BaseCmPer360 = profile.currentCmPer360 > 0 ? (float)profile.currentCmPer360 : 51.95f;`
  3. `IsQuick = quick; _settings = quick ? PsaEngine.Quick : PsaEngine.Normal; RoundIndex = 0;`
  4. `PsaEngine.GetCandidates(BaseCmPer360, _settings, RoundIndex, out var low, out var high); CurrentLow = low; CurrentHigh = high;`
  5. 订阅：先退订再订阅 `_runner.RoundFinished -= OnRoundFinished; += OnRoundFinished; _subscribed = true;`
  6. `_runner.UiSuppressed = true; TestingHighPhase = false; State = FinderState.Testing;`
  7. `_look.SetSensitivity(Dpi, CurrentLow); _runner.Restart();`
- `OnRoundFinished()`（私有）：`State != Testing` 时 return。
  - `!TestingHighPhase`：`ResultLow = _runner.Result; TestingHighPhase = true; _look.SetSensitivity(Dpi, CurrentHigh); _runner.Restart();`（同帧切高档轮，光标由 runner 保持锁定）
  - 否则：`ResultHigh = _runner.Result; State = FinderState.Compare;`（runner 已解锁光标，等用户选）
- `Choose(low)`：`State != Compare` 时 return。
  1. `float chosen = low ? CurrentLow : CurrentHigh;`
  2. `BaseCmPer360 = PsaEngine.NextBase(BaseCmPer360, chosen); RoundIndex++;`
  3. `RoundIndex >= RoundCount`：`PsaEngine.GetFinalInterval(BaseCmPer360, _settings, out var fl, out var fh); FinalLow = fl; FinalHigh = fh; State = FinderState.Done;`
  4. 否则：`GetCandidates(BaseCmPer360, _settings, RoundIndex, …)` 更新 CurrentLow/High；`TestingHighPhase = false; State = Testing; _look.SetSensitivity(Dpi, CurrentLow); _runner.Restart();`
- `SaveAndExit()`：`State != Done` 时 return。
  1. `var profile = PersistenceService.Load<UserProfile>(…ProfilePath); profile.currentCmPer360 = BaseCmPer360; profile.updatedAt = System.DateTime.Now.ToString("o"); PersistenceService.Save(profile, …ProfilePath);`
  2. `var history = PersistenceService.Load<HistoryData>(…HistoryPath);`
     `HistoryOps.Append(history, new SessionRecord { id = System.Guid.NewGuid().ToString("N"), date = System.DateTime.Now.ToString("o"), mode = IsQuick ? "quick" : "normal", roundName = "PSA查找", centerCmPer360 = BaseCmPer360, lowCmPer360 = FinalLow, highCmPer360 = FinalHigh, chosenCmPer360 = BaseCmPer360 });`
     `PersistenceService.Save(history, …HistoryPath);`
  3. `_look.SetSensitivity(Dpi, BaseCmPer360); Cleanup(); _runner.BackToIdle();`
- `Cancel()`：`!IsActive` 时 return；`Cleanup(); _runner.BackToIdle();`
- `Cleanup()`（私有）：`_runner.UiSuppressed = false;` 退订事件（`_subscribed = false`）；`State = Inactive;`
- `OnDestroy()`：若 `_subscribed` 且 `_runner != null` 退订。

**性能红线：本组件不写 Update()，全事件驱动。** IO/字符串只在 Start/Choose/SaveAndExit 发生（非热路径，允许分配）。Testing 期间逐帧零额外开销。

### 2.3 新建 UI/FinderPage.cs（面板分区，禁止整页逐行文字）

`namespace FPSFind.UI`，`Start()` 里 `_finder = FindObjectOfType<FinderController>();`（一次性）。
`OnGUI()`：`_finder == null || !_finder.IsActive` → return。

**布局总则**：固定 Rect（不用 GUILayout）；GUIStyle 懒初始化缓存；文案字符串仅在 `(State, RoundIndex, TestingHighPhase)` 任一变化时重建一次，其余帧复用；按钮在所有 EventType 执行；背景/面板只在 Repaint 绘制。深色背景色与 ResultsPage 一致 `new Color(0.04f,0.05f,0.08f,0.92f)`（static readonly）。

- **Testing**：只画顶部横幅面板（宽 620 高 44，水平居中，y=12）：
  `$"灵敏度查找 · 第{RoundIndex+1}/{RoundCount}轮 · 正在测试{(TestingHighPhase?"高档":"低档")} {(TestingHighPhase?CurrentHigh:CurrentLow):F1} cm/360"`。
  不画全屏背景（准心/统计照常可见），无按钮。
- **Compare**：全屏深色背景 + 标题面板（"第 x/N 轮对比 · 选更好的一档"）+ **左右并排两个成绩面板**（各宽 340 高 280，间距 24，水平居中）：
  - 面板头：`低档 {CurrentLow:F1} cm/360` / `高档 {CurrentHigh:F1} cm/360`
  - 面板内 5 行指标（值来自 ResultLow/ResultHigh）：得分 `F0`、命中率 `P0`、平均到位 `F0` ms、过冲 `P0`、欠冲 `P0`
  - 底部提示面板（宽 704 高 40）："凭手感为主，数据为辅：哪一档打得更舒服？"
  - 两个按钮（各 200×44）："低档更好" → `_finder.Choose(true)`；"高档更好" → `_finder.Choose(false)`
- **Done**：全屏深色背景 + 标题面板"查找完成" + **推荐区间面板**（宽 704 高 120）：
  大字 `$"{FinalLow:F1} ~ {FinalHigh:F1} cm/360"`，小字 `$"中心 {BaseCmPer360:F1} cm/360 · 在区间内按手感微调"` + **游戏换算面板**（宽 704 高 90）：
  `$"CS2 ≈ {GameProfiles.ToGameSensitivity("cs2", _finder.Dpi, _finder.BaseCmPer360):F3}    Valorant ≈ {GameProfiles.ToGameSensitivity("valorant", _finder.Dpi, _finder.BaseCmPer360):F3}"`（DPI 取 FinderController.Dpi）
  + 两个按钮："保存为我的灵敏度" → `SaveAndExit()`；"放弃结果" → `Cancel()`。

## 3. 验收

- 既有 140 个 EditMode 测试必须全部仍通过（设计师 batchmode 执行）。
- 本任务无新增纯逻辑（PsaEngine 已覆盖），不新增测试文件；FinderController 状态机由设计师 Play 验收。
- 编译零 error/warning（新增代码）。

## 4. 文件所有权（越界即失败）

- 修改：`Assets/_Project/Scripts/Engine/TaskRunner.cs`（仅 2.1 两处追加）
- 新建：`Assets/_Project/Scripts/Engine/FinderController.cs`、`Assets/_Project/Scripts/UI/FinderPage.cs`
- 其余一切只读：PsaEngine/PersistenceService/DataModels/GameProfiles/PlayerLook/SceneSetup/ResultsPage/Crosshair/HomePage/SettingsPage（后两者由并行 agent 创建，你不要引用 HomePage/SettingsPage；FinderPage 被 SceneSetup 接线由③号 agent 负责，你不用管接线）。
- 不改 asmdef（Engine/UI 引用已就位）。

## 5. 禁止事项

不 git commit；不改 docs/PLAN/规则文件/SampleScene/场景/资产；不启动编辑器 GUI、不模拟物理输入、不杀进程；写改删只在工作区内；不新增包；不做首页/设置页（②号 agent 的事）；spec 歧义停下报告，不猜。

完成后输出报告：改动文件清单、自检结果（状态机/事件时序/零 GC 符合性）、未尽事项。