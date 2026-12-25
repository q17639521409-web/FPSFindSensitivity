# UI 优化计划（M2-01 · GraphiteAmber 战术仪表）

> 设计师拍板文档，后续实现一律按本文件执行；逐任务施工图仍在派单前写入 docs/specs/（一次一份）。
> 对标：Aim Lab / Kovaak's——**只借功能逻辑，视觉完全独立**（PLAN 4.9：深石墨 + 琥珀金，一眼区别于 Aim Lab 深蓝霓虹圆角卡片）。
> 前置状态：M1 全部功能落地（180/180 单测、独立 exe）；M2-01a 已完成（UiTheme + 首页 uGUI + TMP 中文字体 + Essential Resources）。

## 1. 目标

把"能用的工具页"升级为"有游戏感的训练软件"：

1. **即时反馈**：每个动作同帧有反应（命中闪白/数字脉冲/按钮按压），局后数据立刻可见。
2. **数据可视化**：大数字 + 条形图 + 六维能力图 + 收敛曲线，替代整页文字。
3. **节奏不断**：轮内自动串联不变，段间只加轻量横幅，不加全屏打断（Kovaak's 原则）。
4. **硬指标不变**：热路径零 GC / 灰盒 240FPS+ / 命中→反馈同帧 / 输入无平滑。

## 2. 对标取舍（功能层借鉴清单）

| 来源 | 借鉴的模式 | 落地位置 |
|---|---|---|
| Aim Lab 首页 | 个人状态 + 开始按钮同屏，打开即练 | 首页：个人状态面板 + 主 CTA 大卡片 |
| Aim Lab 任务卡片 | 卡片 = 名称 + 最佳成绩 + 直接开始 | 首页入口卡片带最佳成绩/上次区间 |
| Aim Lab 局后结算 | 大号得分 + 评级 + 六维能力图 + 即时数据 | 结算页：英雄区大分 + 六维雷达 + 分项条形 |
| Aim Lab 瞄准分析 | 趋势图/热力图看进步 | 历史页：灵敏度收敛曲线 + 命中率趋势（热力图 M3） |
| Kovaak's | 少中间屏、轮内不破坏节奏 | 保留 4 段自动流转；段间仅 1s 顶部横幅 |
| Kovaak's 基准条 | 成绩条带阈值刻度，一眼看差距 | 结算分项条形图 + 查找 Done 区间标尺 |
| 两者通用 | 结算数字滚动计数、可跳过 | 结算 count-up 500ms，点击立即完成 |

**不借鉴**：账号/商店/每日挑战/排行榜（M3 再议）、深蓝霓虹圆角卡片视觉、下拉框、数据表格+分页器。

## 3. 现状盘点（2026-12-25）

| 页面 | 现状 | 主要差距 |
|---|---|---|
| 首页 HomePage | 已 uGUI + GraphiteAmber；中央列 5 个等宽按钮 | 无个人状态/最佳成绩；按钮无主次，不像训练软件入口 |
| 对局 HUD | Crosshair OnGUI 左上角一行统计文字 | 无分段进度/倒计时视觉层级；命中无数字反馈；段间无提示 |
| 结算 ResultsPage | OnGUI 3×2 面板 + 两行文字 + 双按钮 | 无大得分英雄区、无图表、无最佳成绩标记、无动效 |
| 查找 FinderPage | OnGUI 横幅/暂停/对比/区间四态 | 对比无差值可视化；区间只有文字无标尺；视觉未升级 |
| 历史 HistoryPage | OnGUI 三面板 + 8 行记录 | 无曲线/趋势，看不出"越用越准" |
| 设置 SettingsPage | OnGUI 2×2 面板，文本输入 + 色块 | 无滑块/实时预览/恢复默认；准心改了看不到效果 |
| 准心 Crosshair | OnGUI 绘制（三样式 + 描边 + 闪白） | 绘制本身达标，保留；统计文字迁出到独立 HUD |

## 4. 全局规范（所有页面共用）

### 4.1 主题 token 扩展（UiTheme，批 G 落地）

- 新增语义色：`HitGreen #3DDC84`、`MissRed #FF5252`——**仅作数据语义**（命中/失误/危险），不做装饰。
- 新增图表色：主序列琥珀金，次序列暖灰 `#8A8F98`，区间带半透明琥珀。
- 新增数字字体：`NumberFont`（Consolas 烘焙静态 SDF，等宽大数字）；标题/正文用雅黑烘焙字体 UiFont。**字体管线（批 G0 定稿）**：编辑期 FontBake.BakeUiFonts 扫描全部脚本字符串字面量烘焙字符集 → Resources/UiFont.asset + NumberFont.asset，UiTheme 走 Resources.Load（exe 乱码根因=运行时动态 OS 字体链路不可靠，静态烘焙彻底规避）；图集自包含全部字形，无需运行时预热。新增文案后重打 exe 前重跑烘焙。
- 面板母题：直角 + 1px 细边框（Outline）+ 重点面板左侧 4px 琥珀刻度条 + 英雄面板四角刻度角标。

### 4.2 布局

- CanvasScaler 1920×1080 参考分辨率（沿用 HomePage 模式）；内容列宽：首页/结算/历史 1200，设置/查找 960。
- 面板间距 16；层级靠字号对比：标题 34 / 大数字 56–72 / 正文 18 / 提示 14。
- 页面一律面板分区（ARCHITECTURE §7），禁止整页逐行文字。

### 4.3 动效预算（预分配 tween，Update 驱动，零逐帧分配）

| 动效 | 时长 | 规则 |
|---|---|---|
| 按钮 hover/按压 | 80–150ms | 颜色三态 + 按压缩放 0.98，同帧响应 |
| 面板进入 | 150–250ms | 缩放 0.96→1 + 淡入，ease-out |
| 结算数字滚动 | 400–600ms | 点击/空格立即完成，信息不丢 |
| 段间横幅 | 1s 自动淡出 | 不暂停、不遮挡准星 |
| 倒计时告急 | 最后 3s 脉冲 | 频率 < 3Hz（光敏安全） |

一屏只有一个视觉主角；不引入 DOTween 等第三方（轻量 tween struct 数组自建）。

### 4.4 音效（批 J，程序化生成，无外部素材/版权风险）

`AudioClip.Create` 一次性生成：UI 点击 / 命中 / 段切换 / 结算计数 tick 四种短音；设置页加音效总开关（settings.json 加字段，旧 JSON 容错兼容）。

### 4.5 导航与光标

- 页面 canvas 互斥（沿用 HomePage 守卫模式）；HUD 全部 `raycastTarget=false`；EventSystem 复用不重复创建。
- ESC：设置/历史/结算 → 返回首页；查找中 → 放弃确认面板（默认焦点"取消"）；Running 中 ESC 暂不响应（防误触丢轮）。
- **对局暂停菜单（ESC 暂停/继续/重开）列 M2-02**，不在本轮 UI 批次内（涉及引擎时间控制，单独做）。
- 页面打开光标解锁、开局同帧锁定（现有机制不变）。

## 5. 逐页目标设计

### 5.1 首页（批 J1 增强）

```
┌──────────────────────────────────────────────────────────┐
│ FPS 灵敏度查找器                          [历史成绩] [设置] │
│ 找到你的最佳灵敏度 · 一轮 60 秒                             │
│ ┌───────────────┐ ┌────────────────────────────────────┐ │
│ │ 当前灵敏度      │ │ 个人状态                            │ │
│ │ 51.95 cm/360  │ │ 最佳得分 1240 · 近10局命中率 78.5%   │ │
│ │ CS2 1.000     │ │ 累计 23 局 · 上次查找区间 44.4–51.6  │ │
│ │ Val 0.350     │ │                                    │ │
│ └───────────────┘ └────────────────────────────────────┘ │
│ ┌──────────────────────────┐ ┌────────────┐ ┌──────────┐ │
│ │ ▶ 快速查找灵敏度（主CTA）   │ │ 正常查找    │ │ 自由训练  │ │
│ │ 约6分钟 · 粗区间±7.5%      │ │ 约14分钟   │ │ 60s/轮   │ │
│ │ 上次区间 44.4–51.6        │ │ 细区间±2.5%│ │ 最佳1240 │ │
│ └──────────────────────────┘ └────────────┘ └──────────┘ │
│ 提示：空格也可开局训练 · 查找全程自动换灵敏度                │
└──────────────────────────────────────────────────────────┘
```

- 主 CTA = 快速查找：唯一琥珀描边大卡片（约为副卡 2 倍宽），其余视觉次要（Aim Lab"打开即练"）。
- 个人状态数据全部走现有 HistoryAnalysis（BestScore / AverageAccuracy(10) / CountSessions / LatestFinderInterval），**不新增 Pure**。
- 空历史：状态面板显示"打完第一局，这里会出现你的数据"引导文案，不写"暂无数据"。
- 历史/设置移到顶栏右侧次要按钮；五按钮语义与动作不变（快速/正常/训练/历史/设置）。
- 卡片 hover 提亮 + 刻度条延展，按压 0.98 缩放；空格 = 自由训练（沿用）。

### 5.2 对局 HUD（批 J1，新组件 HudBar）

```
左上 [■■□□] 静态网格        顶部中央 00:15        右上 得分 240 · 命中 80%
右下 FPS 600（小字）        底部中央（仅 Idle）按空格开始一轮
```

- 分段进度 = 4 个刻度块：当前段琥珀、已完成暖灰、未到深灰；旁接任务名。
- 倒计时顶部中央 Consolas 40px；最后 3s 琥珀→红脉冲（危险升级，<3Hz）。
- 命中计数变化 → 数字 100ms 缩放脉冲 1.15→1；准星闪白保留（同帧）。
- 段间切换 → 顶部横幅"第 2 段 · 极速单靶"1s 淡出，**不暂停不全屏**。
- 字符串仅整秒/计数/状态变化时重建（沿用 Crosshair 现有门控模式）；全部 raycastTarget=false。
- 准心绘制保留 OnGUI（像素级精确、仅 Repaint、零 GC）；Crosshair 只删统计文字职责。
- 引擎侧新增 `TaskRunner.SegmentStarted` 事件（现有 RoundFinished 同模式），HudBar 订阅，不轮询。

### 5.3 结算页（批 G2 重做）

```
┌──────────────────────────────────────────────────────┐
│ 本轮结算 · 标准轮                        [新纪录!] 角标│
│                  1240        ← 72px 大得分 count-up  │
│              命中 80% · 96/120                        │
│ ┌──────┬──────┬──────┐   ┌─────────────────┐        │
│ │ 得分  │命中率 │ 速度  │   │   六维能力图     │        │
│ ├──────┼──────┼──────┤   │  (雷达，琥珀填充) │        │
│ │过冲率 │欠冲率 │ 落点  │   └─────────────────┘        │
│ └──────┴──────┴──────┘                               │
│ 分项条形：静态网格 ████████ 320 · 极速单靶 ██████ 240 …│
│ ┌──────────────────────────────────────────────────┐ │
│ │ 琥珀建议：过冲偏高 → 建议试区间偏低端                 │ │
│ └──────────────────────────────────────────────────┘ │
│            [再来一局（主）]    [返回首页]               │
└──────────────────────────────────────────────────────┘
```

- 六维雷达轴与归一化锚点（Pure ChartMath，常量可单测，全部 clamp 0..1）：
  | 轴 | 公式 |
  |---|---|
  | 命中率 | Accuracy |
  | 速度 | 每分钟命中数 ÷ 120 |
  | 稳定 | 1 − OvershootRate ÷ 0.5 |
  | 到位 | 1 − UndershootRate ÷ 0.5 |
  | 落点 | 1 − MeanHitOffset |
  | 到位时间 | (1500 − AvgTimeToHitMs) ÷ 1200 |
- 分项条形：4 段得分 ÷ 本轮最高段得分；条端数字 + 命中率小字。
- 新纪录角标：本局得分 > 历史最佳（轮末读一次历史，非热路径）。
- 文案全部沿用现有 Pure（ResultPanels / ResultAdvisor），只升级呈现层；六面板标题/数值/解读不变。
- count-up 500ms 可跳过；面板进入 200ms；"再来一局"为主按钮（琥珀），返回次要。

### 5.4 查找流程页（批 I2 重做，四态语义不变）

- **Testing**：顶部横幅升级为"第 2/3 轮 · 高档测试" + 4 段刻度进度（复用 HudBar 母题）。
- **WaitingContinue**：全屏暂停保留（用户要求）；下一档灵敏度 56px 大数字 + 当前→下一档刻度对比 + "点击鼠标继续"脉冲提示；0.3s 防误触不变。
- **Compare**：左右双面板 + 逐指标差值条（优的一侧琥珀着色 + 差值数字）；"选低档/选高档"大按钮；"凭手感为主，数据为辅"提示保留。
- **Done**：**区间标尺**（横向 cm/360 刻度轴：琥珀带 = [low, high]，中心值刻度，当前灵敏度标记）+ 中心值大数字 + CS2/Valorant 换算面板 + [保存为当前灵敏度（主）] [放弃]。
- 标尺刻度算法 Pure `ChartMath.IntervalTicks`（nice-number，5–8 个刻度）。

### 5.5 历史页（批 J2 重做）

```
[累计局数]  [最新推荐区间]  [近期状态]     ← 三统计面板保留
┌──────────────────────────┐ ┌──────────────────────┐
│ 灵敏度收敛曲线（近30局）    │ │ 命中率趋势（近30局）   │
│ 查找局带区间带，训练局标点  │ │ 折线 + 近10局均值虚线  │
└──────────────────────────┘ └──────────────────────┘
最近记录（8 行：日期 · 模式 · 命中率 · 得分 · cm/360）
[返回首页]
```

- 曲线数据：Pure `HistoryAnalysis.RecentSeries(data, n)` 新增（Open 时调用一次，返回预定义 struct 列表）。
- LineChart 自定义 Graphic：OnPopulateMesh 建四边形条带，仅 Open 时 SetVerticesDirty；Y 轴 3–4 刻度。
- 空数据：曲线区显示"再打几局，这里会出现你的收敛曲线"引导。
- 记录保持行式但面板化呈现；**不做表头排序/分页器**（游戏 UI 红线）。

### 5.6 设置页（批 I1 重做，2×2 分组保留）

- 游戏与灵敏度：DPI/灵敏度 = 数值框 + 步进按钮（±），cm/360 实时大数字联动。
- 画面：FOV / 帧率上限 = **滑块带当前值，拖动即时生效**（写盘按值变化门控，每帧至多一次）。
- 准心：样式/颜色 = 分段按钮 + 色块，**右侧实时预览面板**（按当前设置画准心样例，所见即所得）。
- 靶子：色块选择 + 预览球即时变色（现有 SetTargetColor 链路）。
- 每面板"恢复默认"小按钮；与默认值不同的项标琥珀点。
- 不用下拉框（分段控件替代）；ApplyAll 即时应用链路与首帧 Update 应用时序保留。

## 6. 共享组件与图表技术路径

- **UiKit 静态构建器**（批 H 创建，后续批扩展）：Panel（边框+刻度条）/ Button（三态+按压缩放）/ BigNumber（Consolas）/ Segmented / Slider / Swatch / Toast。全部 Awake 一次性构建，Update 零 GC。批 G 结算页先按 HomePage 模式自带构建器（减少跨 agent 契约面），UiKit 在 HUD 批抽取复用。
- **图表 = 自定义 MaskableGraphic**（UI/Charts/）：BarChart / RadarChart / LineChart / IntervalRuler。OnPopulateMesh 用 VertexHelper 建顶点，数据变化才 SetVerticesDirty；**不引第三方图表库**（避免 GC 与依赖；思路参考社区 uGUI 画线方案，自实现小件）。
- **轻量 tween**：预分配 struct 数组 + Update 驱动 + 完成回调；不用 DOTween。
- 字体：雅黑（中文）+ Consolas（数字）双**烘焙静态** TMP（批 G0 FontBake），Resources.Load 加载，exe 内零运行时字体依赖。

## 7. 任务拆分与派单计划

实现 = 子 agent（模型 Deepseek v4.1-flash）；设计师写 spec / 审查 / 统一提交。文件所有权互斥，公共 API 契约在两份 spec 中逐字固定（批 C/D 成熟做法）。

| 批 | 任务 | 所有权文件 | 依赖 |
|---|---|---|---|
| **G**（M2-01b 结算+图表+乱码修复，2026-12-25 执行） | G0：FontBake 字体烘焙 + UiTheme 扩展（修 exe 中文乱码） | Editor/FontBake.cs(新)、UI/UiTheme.cs | 无 |
| | G1：Pure ChartMath（雷达归一化/条形归一化/IntervalTicks）+ 单测 | Pure/ChartMath.cs、Tests/ChartMathTests.cs | 无 |
| | G2：ResultsPage uGUI 重做 + BarChart/RadarChart（自带构建器，UiKit 移批 H） | UI/ResultsPage.cs、UI/Charts/BarChart.cs、RadarChart.cs(新) | G0/G1 API 契约 |
| | M1-15（用户反馈随行）：每轮开局视角回正 + Gridshot 靶径 0.8→0.5 | Engine/PlayerLook.cs、Engine/TaskRunner.cs、Engine/Editor/SceneSetup.cs、Settings/Gridshot.asset | 无 |
| **H**（M2-01c HUD+历史，2026-12-25 执行，拆 3 agent） | H1（c1）：UiKit 共享构建器（仅构建期） | UI/UiKit.cs(新) | 无 |
| | H2（c2）：HudBar + Crosshair 瘦身 + TaskRunner.SegmentStarted + SceneSetup 接线 | UI/HudBar.cs(新)、UI/Crosshair.cs、Engine/TaskRunner.cs、Engine/Editor/SceneSetup.cs | c1 UiKit 契约 |
| | H3（c3）：HistoryPage uGUI + LineChart + HistoryAnalysis.RecentSeries + 单测 | UI/HistoryPage.cs、UI/Charts/LineChart.cs(新)、Pure/HistoryAnalysis.cs、Tests/HistoryAnalysisTests.cs | c1 UiKit 契约 |
| **I**（M2-01d 设置+查找，2026-12-25 执行，拆 3 agent） | I1（d1）：UiKit 控件扩展（Slider/Segmented/SwatchRow/InputField/Toggle/StylePrimary） | UI/UiKit.cs(扩展) | H1 UiKit |
| | I2（d2）：SettingsPage uGUI（滑块/分段/准心实时预览/靶色预览球/恢复默认+差异琥珀点） | UI/SettingsPage.cs、UI/CrosshairPreview.cs(新) | d1 UiKit 契约 |
| | I3（d3）：FinderPage uGUI 四态（差值条/区间标尺）+ IntervalRuler + FinderPrompts 扩展 + 单测 | UI/FinderPage.cs、UI/Charts/IntervalRuler.cs(新)、Pure/FinderPrompts.cs、Tests/FinderPromptsTests.cs | d1 UiKit 契约、G1 ChartMath |
| **J**（M2-01e 首页+导航+音效） | J1：HomePage 增强（个人状态+主CTA卡片+ESC） | UI/HomePage.cs | H2 历史 API |
| | J2：Sfx + UiNav + 其余页面 ESC/音效接线 | UI/Sfx.cs(新)、UI/UiNav.cs(新)、Results/History/Settings/Finder/HudBar 接线、Pure/DataModels.cs(音效开关字段)、Engine/Shooting.cs(订阅不改逻辑) | G/H/I 完成 |

每批流程：设计师写 spec → 派单 → 审查 → batchmode 跑相关测试子集 → 场景重建（如需）→ **用户 Play 验收** → 统一 git 提交。J 完成后重打 exe（M2-01 收尾），全量测试仅此时跑一轮。

## 8. 量化验收（每批通用）

- EditMode：现有 180 + 新增用例全部通过（每批只跑相关子集）。
- 零 GC：Update/OnGUI 逐帧路径无 new/LINQ/字符串拼接（审查 + Profiler 抽查）；字符串仅状态变化/页面打开时构建。
- 帧率：灰盒 240FPS+ 不回落；Running 期间无字体图集重建卡顿（预热保证）。
- 反馈延迟：命中→闪白/数字脉冲同帧；按钮按下→颜色变化同帧。
- 动效全部可跳过，跳过后信息完整；count-up 点击即完成。
- 画面/视觉效果一律交用户 Play 判定，agent 只报数据。

## 9. 风险与对策

| 风险 | 对策 |
|---|---|
| TMP 动态图集重建致对局卡顿 / exe 乱码 | 已改烘焙静态字体（批 G0）：图集自包含全部 UI 字形，运行时零图集重建、零 OS 字体依赖 |
| uGUI 输入与光标锁冲突 | HUD 全 raycastTarget=false；页面互斥守卫；EventSystem 复用（HomePage 已验证模式） |
| 图表网格 GC | OnPopulateMesh + VertexHelper，仅数据变化重建；数据只在 Open/轮末取 |
| OnGUI→uGUI 迁移语义回归 | 每份 spec 附"语义不变清单"（按钮动作/状态守卫/防误触），审查逐项核对 |
| 并行批公共文件冲突 | 所有权表（§7）+ 跨任务 API 契约逐字固定；编译/测试/提交串行 |
| 音效素材版权 | 程序化生成 AudioClip，零外部素材 |