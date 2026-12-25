# M2-01c2 对局 HUD 顶栏 + 准心瘦身（批 H 第 2/3 份）

> 并行任务：M2-01c1（UiKit）、M2-01c3（历史页）。跨任务契约逐字固定。
> 目标设计见 docs/UI_OPTIMIZATION_PLAN.md §5.2（对局 HUD）。

## 1. 目标

1. 新组件 HudBar（uGUI）：分段进度刻度块 + 任务名 / 顶部中央倒计时 / 右上得分命中率 / 右下 FPS / Idle 底部开局提示 / 段间 1s 横幅 / 命中数字脉冲 / 最后 3s 倒计时告急脉冲。
2. Crosshair 瘦身：只保留准心绘制 + 命中闪白，删除统计文字/FPS/Idle 提示职责（迁往 HudBar）。
3. TaskRunner 新增 SegmentStarted 事件（RoundFinished 同模式），HudBar 订阅，不轮询。
4. SceneSetup 挂接 HudBar。

## 2. 开工前必读

1. 本任务书
2. docs/UI_OPTIMIZATION_PLAN.md §4.3 动效预算、§5.2；docs/ARCHITECTURE.md §6；docs/CONVENTIONS.md
3. FPSFindSensitivity/Assets/_Project/Scripts/UI/Crosshair.cs（瘦身对象，先通读）
4. FPSFindSensitivity/Assets/_Project/Scripts/UI/HomePage.cs（uGUI 守卫/Canvas/EventSystem/OnDestroy 写法范本）
5. FPSFindSensitivity/Assets/_Project/Scripts/Engine/TaskRunner.cs（改动对象）、Shooting.cs（HitMarker/Hits/Shots 只读）
6. FPSFindSensitivity/Assets/_Project/Scripts/Engine/Editor/SceneSetup.cs（挂接点）
7. FPSFindSensitivity/Assets/_Project/Scripts/UI/UiTheme.cs（只读）

## 3. 文件所有权（互斥，越界即违规）

只允许改/增四个文件（相对 FPSFindSensitivity/Assets/_Project/）：
- 新增 Scripts/UI/HudBar.cs
- 改 Scripts/UI/Crosshair.cs（仅删除统计职责，绘制代码一律不动）
- 改 Scripts/Engine/TaskRunner.cs（仅新增 SegmentStarted 事件与触发点）
- 改 Scripts/Engine/Editor/SceneSetup.cs（仅 HUD 段追加一行 AddComponent）

不得改 UiTheme/HomePage/ResultsPage/FinderPage/HistoryPage/SettingsPage/Pure/测试/docs/asmdef。

## 4. 跨任务契约（并行 agent 正在实现，按契约编码，不得自行实现、不得更改签名）

FPSFind.UI.UiKit（M2-01c1，签名见其 spec §4）：CreateRect / CreateImage / CreateText / CreateNumber / PlaceTop / Stretch / CreateAccentBar / CreatePanel / CreateButton / CreateCanvas(string,int) / EnsureEventSystem()。
编译时若 UiKit 暂缺属并行时序问题，设计师集中处理，你按契约写即可。HudBar 无按钮，**不需要** EnsureEventSystem。

## 5. TaskRunner 改动（两处，逐字固定）

### 5.1 事件声明（RoundFinished 声明之后追加）

```csharp
/// <summary>段开始事件（BeginSegment 末尾、State=Running 之后触发；参数为段下标 0 起）。订阅者不得在其中 Restart。</summary>
public event System.Action<int> SegmentStarted;
```

### 5.2 触发点（BeginSegment 的最后一条语句，State = TaskState.Running; 之后）

```csharp
SegmentStarted?.Invoke(_segIndex);
```

其余一律不动（BeginRound/EndSegment/RoundFinished 语义保持；EndSegment 同帧切段时 BeginSegment 内触发，天然覆盖段间切换）。

## 6. Crosshair 瘦身（只删不改）

删除：IdleHintText 常量、_lastHits/_lastShots/_lastState/_lastSecondsLeft/_lastTaskName/_statsText/_frameCount/_fpsTimer/_fps/_fpsWindowExpired 字段、Update 中 FPS 窗口段、OnGUI 中统计字符串构建段与末尾 GUI.Label。
保留：_runner FindObjectOfType 与 Finished 隐藏守卫、_shooting FindObjectOfType 与 HitMarker 订阅/退订（闪白）、_flashTimer 递减、ApplySettings、EnsureRingTexture、全部准心绘制代码（逐字不动）。
Update 只剩闪白计时递减。类注释改为「准心绘制 + 命中闪白（OnGUI，像素级精确）；统计文字职责已迁 HudBar（M2-01c）」。

## 7. HudBar 设计（新组件，FPSFind.UI.HudBar : MonoBehaviour）

### 7.1 构建（Awake 一次性）

- UiTheme.EnsureFont(); UiTheme.EnsureNumberFont();
- Canvas = UiKit.CreateCanvas("HudCanvas", 5)（首页 10 / 结算 20 之下）；全部图形 raycastTarget=false（UiKit 默认即 false）。
- 布局（1920×1080 参考分辨率，固定锚点，不用 LayoutGroup）：
  - **左上分段区**：根节点锚 (0,1)、pivot (0,1)、pos (24,-20)。4 个刻度块 Image 各 20×10、水平间距 6（预建 4 个，段数不足 4 时多余块 SetActive(false)，只在状态变化时操作）；块右侧 12px 接任务名 TMP（FontBody、TextPrimary、左对齐）。
  - **顶部中央倒计时**：锚 (0.5,1)、pivot (0.5,1)、pos (0,-16)、size (200,52)；UiKit.CreateNumber、40px、TextPrimary、Center。
  - **右上统计**：锚 (1,1)、pivot (1,1)、pos (-24,-20)、size (420,32)；CreateText FontBody、TextPrimary、右对齐（MidlineRight）。
  - **右下 FPS**：锚 (1,0)、pivot (1,0)、pos (-24,16)、size (160,24)；CreateText FontHint、TextSecondary、右对齐。
  - **底部中央 Idle 提示**：锚 (0.5,0)、pivot (0.5,0)、pos (0,24)、size (800,32)；CreateText FontBody、TextSecondary、Center；常量 `"按 空格 开始一轮（4 个项目 · 60 秒）"`。
  - **段间横幅**：锚 (0.5,1)、pivot (0.5,1)、pos (0,-80)、size (600,40)；CreateText FontTitle 34→用 UiTheme.FontBody 放大不行，直接用 fontSize=28、TextPrimary、Center；挂 CanvasGroup（初始 alpha=0）；不遮准星（顶部区域）。

### 7.2 引用与订阅（Start）

_runner = FindObjectOfType<TaskRunner>(); _shooting = FindObjectOfType<Shooting>();
先退订再订阅：_runner.SegmentStarted += OnSegmentStarted; _shooting.HitMarker += OnHitMarker;
OnDestroy 退订 + Destroy(canvas.gameObject)。

### 7.3 可见性守卫（Update，仅布尔比较，变化才切 canvas.enabled）

visible = _runner != null && !_runner.UiSuppressed && _runner.State != TaskState.Finished。
（查找期间 UiSuppressed=true → HUD 整体隐藏，FinderPage 自带横幅；Finished → 结算页接管。）

### 7.4 逐帧逻辑（Update，零 GC）

- **倒计时**：仅 Running。secondsLeft = Mathf.CeilToInt(_runner.TimeLeft)；整数变化才重建字符串（格式 mm:ss，如 "00:15"，用 secondsLeft/60 与 %60 拼，ToString("D2") 仅在变化帧）。最后 3s（secondsLeft<=3）颜色在 Accent 与 MissRed 间脉冲：Mathf.PingPong(Time.time * 2f, 1f) 驱动 Color.Lerp（频率 2Hz < 3Hz 光敏安全）；>3s 恢复 TextPrimary（只在跨越阈值帧赋一次）。非 Running 时倒计时 gameObject.SetActive(false)（状态变化帧操作一次）。
- **右上统计**：仅 Running 且 Hits/Shots 与缓存不同才重建：`$"得分 {TaskScoring.Score(shots, hits)} · 命中 {accuracy:P1}"`（accuracy = shots>0 ? (float)hits/shots : 0f，用 FPSFind.Pure.TaskScoring）。命中变化帧 _pulseTimer = 0.1f。
- **命中脉冲**：_pulseTimer>0 时递减，右上统计 rect.localScale = 1 + 0.15 * (_pulseTimer / 0.1f)（1.15→1，100ms）；归零帧复位 Vector3.one。纯浮点，零分配。
- **FPS**：0.25s 窗口计数（Crosshair 原算法照搬），窗口到期才重建 $"FPS {_fps}"。
- **横幅**：_bannerTimer>0 时递减；alpha = _bannerTimer > 0.6f ? 1f : _bannerTimer / 0.6f（前 0.4s 全显、后 0.6s 淡出，总 1s）；归零帧 CanvasGroup.alpha=0。不暂停、不全屏。
- **Idle 提示**：仅 State==Idle 显示（状态变化帧 SetActive 一次）。
- 状态切换（Idle↔Running）帧：刷新刻度块颜色与任务名、倒计时/统计/提示的 SetActive。用 _lastState 缓存比较。

### 7.5 事件回调

- OnSegmentStarted(int index)：重建横幅文案 `$"第 {index + 1} 段 · {_runner.GetSegmentName(index)}"`（事件驱动，非逐帧）；_bannerTimer = 1f；刷新刻度块（<index 暖灰 TextSecondary=已完成、==index 琥珀 Accent=当前、>index 深灰 Border=未到）与任务名文本。
- OnHitMarker()：_pulseTimer = 0.1f（与 Crosshair 闪白同帧）。
- 开局首段：BeginRound→BeginSegment 触发 SegmentStarted(0)，天然覆盖；Idle→Running 状态帧兜底刷新一次刻度（防订阅时序）。

### 7.6 红线

- Update 逐帧：仅布尔/整数/浮点比较与计时；字符串只在整秒变化/计数变化/FPS 窗口到期/事件回调时构建。无 LINQ、无 new 集合、无逐帧拼接。
- 不新增轮询输入；不动光标；全部 raycastTarget=false。
- 语法引号 ASCII 直引号；注释中文。

## 8. SceneSetup 改动（一处）

hudGo.AddComponent<FPSFind.UI.HistoryPage>(); 之后追加：
```csharp
hudGo.AddComponent<FPSFind.UI.HudBar>();
```
HudBar 无序列化字段，不需 SerializedObject 接线。其余一律不动。

## 9. 验收

- 设计师集中：batchmode 单测回归 + 场景重建（核对 HUD 组件数 +1）+ 字体重烘焙（新文案）+ exe 重打。
- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/测试、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

最终回复：改动文件清单、关键实现点、语义保留自查（Crosshair 绘制逐字未动 / TaskRunner 仅两处 / 零 GC 门控逐项）、遇到的问题（如有）。