# 架构设计（ARCHITECTURE）

> 总设计师维护。实现者子 agent 只读，不得修改。与 PLAN.md 冲突时以 PLAN.md 的决策为准，并报告设计师。

## 1. 模块划分与依赖规则

```
Pure（纯逻辑，禁止引用 UnityEngine）
├─ SensitivityMath   cm/360 ↔ 游戏灵敏度换算
├─ GameProfiles      游戏 yaw 常量与推荐 FOV（M1 先做 CS2/Valorant）
├─ PsaEngine         PSA 轮次调度与收敛（输入配置+用户选择，输出区间）
├─ MetricsAnalyzer   落点偏移/过冲/欠冲/到位时间统计（输入轨迹采样数据）
├─ DataModels        Settings/UserProfile/SessionRecord POCO + JSON 序列化
├─ HistoryAnalysis   历史统计（最新选定/最新区间/近期命中率/最高分，M1-12a；RecentSeries 曲线序列，M2-01c3）
├─ FinderPrompts     查找流程文案（暂停 M1-13a；四态横幅/对比差值/区间换算 M2-01d3）
└─ ChartMath         图表纯逻辑：雷达六维归一化/条形归一化/区间标尺刻度（M2-01b1）

Engine（引擎层，可引用 Pure）
├─ InputService      Input System 原始鼠标增量采集
├─ CameraRig         视角旋转（灵敏度/FOV 生效）
├─ TargetSystem      靶子生成/运动/命中判定（含落点记录）
├─ TaskRunner        按 TaskDefinition(ScriptableObject) 驱动单局任务；事件 RoundFinished / SegmentStarted(int 段下标)（M2-01c2）
├─ FinderController  PSA 流程编排（TaskRunner + PsaEngine + MetricsAnalyzer）
├─ PersistenceService 本地 JSON 读写（Application.persistentDataPath）
└─ TrainingHistoryWriter 训练轮末自动写历史（事件驱动，M1-12b）

UI（可引用 Pure + Engine）
├─ UiTheme           GraphiteAmber 主题 tokens + 字体入口（烘焙资产优先）
├─ UiKit             uGUI 共享构建器（仅构建期调用：Panel/Button/Text/Number/Canvas/EventSystem，M2-01c1；Slider/Segmented/SwatchRow/InputField/Toggle/StylePrimary，M2-01d1）
├─ Charts/           自定义 MaskableGraphic 图表：BarChart/RadarChart（M2-01b2）/LineChart（M2-01c3）/IntervalRuler 区间标尺（M2-01d3）
├─ HudBar            对局 HUD：分段刻度/倒计时/得分命中率/FPS/段间横幅/命中脉冲（M2-01c2）
├─ CrosshairPreview  设置页准心实时预览（MaskableGraphic，M2-01d2）
└─ 首页 / 查找页（四态 uGUI，M2-01d3） / 设置页（uGUI，M2-01d2） / 准心（仅绘制+闪白） / 结果页 / 历史页
```

**字体管线（M2-01b0，exe 乱码修复后定稿）**：中文/数字一律用**编辑期烘焙的静态 SDF TMP 字体资产**——`Editor/FontBake.BakeUiFonts()` 扫描 Scripts 全部字符串字面量取字符集，从系统微软雅黑烘焙 `Resources/UiFont.asset`（2048²，多图集）、Consolas 烘焙 `Resources/NumberFont.asset`（ASCII，1024²）；UiTheme.EnsureFont/EnsureNumberFont 走 `Resources.Load`，缺失才回退动态 OS 字体（仅编辑器兜底）。**禁止在打包产物里依赖运行时动态 OS 字体链路**（exe 内字形异常根因）。新增 UI 文案后、重打 exe 前必须重跑 BakeUiFonts。

依赖规则（asmdef 强制）：
- Pure 不引用任何引擎程序集（`noEngineReferences: true`），可被 EditMode 单测直接覆盖。
- Engine → Pure；UI → Pure + Engine；禁止反向引用、禁止循环。
- **asmdef 不自动引用包程序集**：Engine 的 references 必须含 `Unity.InputSystem`（Input System 包的 asmdef 名），用到其他包时同理显式添加。
- UI 不直接写文件，一律走 PersistenceService。

## 2. 目录与程序集

```
FPSFindSensitivity/Assets/_Project/
├─ Scripts/Pure/     FPSFind.Pure.asmdef
├─ Scripts/Engine/   FPSFind.Engine.asmdef
├─ Scripts/UI/       FPSFind.UI.asmdef
├─ Tests/EditMode/   FPSFind.Tests.EditMode.asmdef
├─ Settings/         ScriptableObject 任务配置（M1 起）
├─ Scenes/           游戏场景（M1 起，不动 SampleScene）
└─ Prefabs/ Art/     M1 起
```

## 3. 灵敏度换算（已验证公式）

```
cm/360 = 360 * 2.54 / (dpi * sensitivity * yaw)
sensitivity = 360 * 2.54 / (dpi * cmPer360 * yaw)
```

| 游戏 | yaw | 验证锚点 |
|---|---|---|
| CS2 / CS:GO | 0.022 | 800 DPI × sens 1.0 → 51.95 cm/360 |
| Valorant | 0.07 | 800 DPI × sens 0.35 → 46.66 cm/360 |

- 参数非法（dpi/sens/yaw ≤ 0）抛 ArgumentOutOfRangeException。
- 锚点数值作为单测夹具，误差容差 0.01 cm。

## 3.5 FOV 约定（M1-02 起）

- 对外语义一律**水平 FOV**（对齐 CS2/Valorant 设置习惯）；Unity Camera.fieldOfView 是垂直值，运行时换算：
  `vFov = 2 * atan( tan(hFov/2) / aspect )`（FovMath.HorizontalToVerticalFov，Pure 层）。
- 默认水平 106°（CS2 fov_desired 90 @4:3 在 16:9 的等效值）；锚点：106.26°@16:9 → 垂直 73.74°，103°@16:9 → 70.53°（Valorant）。
- 宽高比变化时自动重算。settings.json 的 fov 字段按水平语义解释。

## 4. PSA 配置（默认值，全部可配）

```
nextBase = (base + chosen) / 2
low = base * (1 - spread)，high = base * (1 + spread)
最终区间 = 末轮 base * (1 ± lastSpread/2)
```

| 模式 | 轮数 | spread 序列 | 单值时长 | 末轮区间 |
|---|---|---|---|---|
| normal | 7 | 0.50, 0.50, 0.40, 0.30, 0.20, 0.10, 0.05 | 60s（一个标准轮） | ±2.5% |
| quick | 3 | 0.50, 0.30, 0.15 | 60s（一个标准轮） | ±7.5% |

- 基线来源：历史档案上次结果；无历史则用户当前灵敏度。
- **切换暂停（M1-13，用户要求）**：低档→高档轮、Compare 选档后均进入 `WaitingContinue`——全屏面板预告下一档灵敏度 +「点击鼠标继续」（文案 Pure/FinderPrompts），`ContinueNextRound()` 才应用新灵敏度开跑；0.3s 防误触（防轮末最后一发的点击跳过提示）。暂停期间 runner 为 Finished（光标解锁/靶子隐藏/射击停），UiSuppressed 保持 true。
- 每轮两个值各跑一个标准轮（M1-07b 起 4 段×15s=60s），指标 + 用户选择共同决定 chosen（M1 以用户选择为主，指标做提示）。
- 算法实现：Pure/PsaEngine（M1-08a），Quick/Normal 配置即上表；流程编排 FinderController 属后续 spec。

## 5. 数据 schema（本地 JSON，存 Application.persistentDataPath/FPSFindSensitivity/）

settings.json：
```json
{
  "dpi": 800,
  "gameProfile": "cs2",
  "sensitivity": 1.0,
  "fov": 90,
  "crosshair": { "style": "cross", "color": "#00FF00FF", "size": 4, "gap": 2, "outline": true, "centerDot": false },
  "target": { "color": "#FF4444FF" },
  "video": { "fpsCap": 0, "vSync": false, "resolution": "1920x1080" }
}
```

profile.json：
```json
{ "mousepadWidthCm": 45, "mainGame": "cs2", "currentCmPer360": 51.95, "updatedAt": "2026-12-25T00:00:00+08:00" }
```

history.json（与 Pure/DataModels.cs 的 SessionRecord 一致，M1-12b 起含 playedCmPer360）：
```json
{
  "sessions": [
    {
      "id": "20261225-001",
      "date": "2026-12-25T00:00:00+08:00",
      "mode": "quick",
      "roundName": "PSA查找",
      "result": { "Shots": 120, "Hits": 96, "Accuracy": 0.8, "Score": 960 },
      "centerCmPer360": 48.0,
      "lowCmPer360": 44.4,
      "highCmPer360": 51.6,
      "chosenCmPer360": 47.5,
      "playedCmPer360": 48.0
    }
  ]
}
```

- result 为 SessionResult struct 的 JsonUtility 序列化（完整字段见 SessionResult.cs，示例从简）。
- 训练局：mode=training、center/low/high/chosen=0、playedCmPer360=本局实际 cm/360；查找局由 FinderController.SaveAndExit 写入。
- 列表头部最旧、尾部最新；HistoryOps.Append 超 200 条裁剪最旧。
- 基线回退链（M1-12b 落地）：历史最新 chosenCmPer360 → 档案 currentCmPer360 → 51.95。
- 读取失败/文件缺失：回退默认值并记录警告，不崩溃。
- 版本字段后续按需加，M1 从简。

## 6. 性能红线

- 输入/相机热路径禁止逐帧 GC 分配（Update 内不用 LINQ、不 new 集合）。
- 帧率目标：灰盒场景 240 FPS+ 稳定；输入不做平滑。
- 运行时画面基准（PerformanceSettings，M1-02b 起）：垂直同步默认**关**、帧率默认**不限**（targetFrameRate=-1）、MSAA 4x；
  不依赖 QualitySettings 档位默认值（Ultra 档 vSyncCount=1 会锁帧）。设置页后续接管这三个开关。
- 拖影排查顺序：Windows 输出刷新率（用户 600Hz 屏须系统设 600Hz）→ 游戏 FPS（HUD 有计数）→ 垂直同步/帧率上限。
- **效率/延迟优先（用户规定）**：每份 spec 必须包含热路径零 GC、无平滑、事件驱动不轮询、对象池复用（会话中不 Instantiate/Destroy）等约束；
  命中→反馈同帧完成；验收给量化指标（FPS/GC/延迟），不写"效果良好"。

## 7. UI 与场景约定（用户规定，2026-12-25）

- **页面一律面板分区**：多个面板组成网格，每面板承载一类内容（标题 + 大号数值 + 一行解读）；禁止整页逐行堆文字。
- **场景为封闭房间**（六面体，内空间 x±8 / z[-8,4] / 高 5），靶子只贴正面墙（Wall_North 内表面 z=-8）生成；
  球心离墙 = 半径 + 0.05 间隙（spawnDistance：直径 0.5→7.7，0.8→7.55）。房间 cube 关阴影投射，保证平行光照明。
- 动态/移动靶不在新手轮：后期作为独立进阶地图。