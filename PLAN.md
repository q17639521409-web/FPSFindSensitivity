# FPSFindSensitivity 项目计划

> 约定：本文件是阶段性内容（进度、决策、调试结论）的唯一载体，随迭代持续更新并 git 提交。
> AGENTS.md / CODEBUDDY.md 只存放长期有效的项目规则，不写进度。

## 1. 项目定位

- 一句话：FPS 灵敏度查找工具，后期扩展为 Aim Lab 式多训练项目平台。
- 核心卖点：用 PSA 方法（Perfect Sensitivity Approximation，低/高对比、区间逐轮收敛）帮用户找到最佳灵敏度；训练项目数据驱动、可持续扩充。
- 核心体验（2026-12-24 用户补充）：
  - 输出**推荐区间**而非单一值，用户在区间内自选（灵敏度本就不是精确单值）。
  - **点击落点多维分析** + 过冲/欠冲检测，给出方向性提示。
  - **快速 / 正常双模式**，尊重用户时间。
  - **历史档案**：每次读取上次结果做基线，跨次收敛，越用越准。
  - **首页导航 + 个性化设置**：游戏配置（先 CS2 / Valorant）、准心样式、小球颜色等。
- 产品对标：Oblivity（灵敏度查找）、Aim Lab（训练平台，Unity 引擎）。
- 代码参考：
  - Scope（MIT，Unity，github.com/nagahole/scope）：17 场景、20 游戏灵敏度预设、raw input/FOV/帧率设置，架构可借鉴。
  - SharpShot（Unity）：训练项目 + Sensitivity Finder 组合形态参考。
  - LibreAim（GPLv3，Godot）：仅参考思路，**不复制代码**（GPL 传染，会锁死商业化）。

## 2. 技术决策

| 项 | 决策 | 状态 |
|---|---|---|
| 引擎 | 保留现有团结引擎 1.8.3（Unity 2022.3 LTS）项目，C# | 推荐，待拍板 |
| 平台 | Windows 原生 exe | 假设，待拍板 |
| 输入 | 新 Input System（需添加 com.unity.inputsystem 包）；raw input，禁系统鼠标加速 | 计划 |
| 渲染 | Built-in 管线（灰盒+靶子，画面需求极低）；后期需要再迁 URP | 推荐 |
| 灵敏度单位 | cm/360 统一物理单位 + 各游戏配置文件换算 | 计划 |
| 任务系统 | ScriptableObject 数据驱动任务配置，新增项目=加配置；查找模式（快速/正常）也是配置 | 计划 |
| 数据存储 | 本地 JSON：用户档案 + 会话历史 + 设置（M1）；需要时升级 SQLite（M2+） | 计划 |

## 3. 架构（五层 + 查找流程）

```
输入层   raw input / DPI / cm/360 / 游戏灵敏度换算 / FOV 设置
核心层   FPS 相机 / 靶子生成与运动 / 命中判定(含落点偏移) / 轨迹分析(过冲/欠冲) / 计时计分
任务层   TaskDefinition(ScriptableObject)：靶子大小/数量/运动规则/时限/计分公式
数据层   用户档案 + 每局指标(命中率/落点/过冲欠冲/跟靶时间) → 本地 JSON → 历史曲线
UI 层    首页(导航) / 查找选择页 / 设置页 / 训练 HUD / 结果页(区间+提示)
Finder   PSA 流程控制器：快速/正常双模式配置，复用任务层标准任务，输出推荐区间
```

关键原则：第一天就把训练项目做成数据；PSA 查找器只是一个特殊任务流程，前期任务后期全部复用。

## 4. 产品设计要点（2026-12-24 用户补充需求）

### 4.1 多维指标（不只命中率）
- **落点偏移**：命中点相对靶心的向量（按靶半径归一化），统计系统性偏向（总偏左/偏上）与离散度。
- **过冲/欠冲**：甩枪时准星越过靶心再回拉=过冲；停不到位需二次修正=欠冲；统计各自比率。
- 辅助指标：修正次数、到位时间、跟靶时间、反应时间。
- 事实说明：Aim Lab 公开资料仅提及采集命中率/反应时间/移动模式，是否用落点做灵敏度推荐无公开细节；落点分析本方案自建，技术可行。

### 4.2 区间输出（不是单值）
- PSA 收敛终点本就是走廊（正常模式末轮约 ±2.5%）：输出**中心值 + 推荐区间**，同时给 cm/360 与各游戏换算值。
- 结合过冲/欠冲比率，提示用户选区间内偏高或偏低端。
- 用户最终在区间内自选，尊重手感差异。

### 4.3 过冲/欠冲提示（规则示例）
- 过冲率高 → "经常甩过头，建议试区间偏低端"。
- 欠冲率高 / 二次修正多 → "经常不到位，建议试区间偏高端"。
- 落点系统性偏向 → 提示对应方向问题（与灵敏度无关的握姿/发力问题也能暴露）。

### 4.4 双模式（模式=配置，复用同一任务引擎）

| 模式 | 轮数 | 单值测试时长 | 总时长 | 结果精度 |
|---|---|---|---|---|
| 快速 | 3 | 60s（一个标准轮） | ~6 min | 粗区间（约 ±7.5%） |
| 正常 | 7 | 60s（一个标准轮） | ~14 min | 细区间（约 ±2.5%） |

（2026-12-25 用户反馈一轮偏长：标准轮 90s→60s，PSA 单值测试随之定为一个标准轮 60s。）

- 轮数/时长/扩散系数全部做成配置，默认值如上，可调。
- **快速模式 + 历史档案 = 多次短 session 逐步收敛**：单次粗，但每次以上次结果为基线，几次下来逼近正常模式精度，兼顾时间与准确性。

### 4.5 历史档案与跨次收敛
- 本地 JSON 两部分：
  - 用户档案：DPI、鼠标垫可用宽度、主玩游戏、FOV、当前灵敏度。
  - 会话历史：日期、模式、各项指标、结果区间。
- 启动时读取上次结果作为新基线（PSA re-center），逐次收窄。
- 进度展示：灵敏度变化曲线、指标趋势（M2 完善）。
- 隐私：仅本地存储，不上传。

### 4.6 页面结构（2026-12-24 用户补充：首页导航）

```
首页(主菜单)
├─ 灵敏度查找 → 查找选择页(快速/正常 + 任务选择) → 训练 HUD → 结果页(区间+提示+换算)
├─ 训练项目（M2 起）
├─ 历史成绩（M1 简版列表，M2 曲线）
└─ 设置页
```

- 首页是入口枢纽，点击条目跳转对应页面；查找流程从选择页开始。
- 结果页可"保存为当前灵敏度"，写入历史档案。
- **结果页形态（2026-12-25 用户补充）**：不是 HUD 一行小字，而是跳转独立页面，分块展示指标+文字解读+综合建议（M1-06）。

### 4.7 设置项（2026-12-24 用户补充）

| 分类 | 内容 | 阶段 |
|---|---|---|
| 游戏配置 | **先做 CS2、Valorant 两款**（换算系数 + 推荐 FOV），Apex 等后续补充 | M1 两款 / M2 扩充 |
| 鼠标 | DPI、当前灵敏度、cm/360 实时显示 | M1 |
| 准心 | 样式（点/十字/圆等）、颜色、大小、间隙、描边 | M1 |
| 靶子 | 小球颜色（取色器）、大小；色盲友好配色 | M1 颜色 / M2 其余 |
| 画面 | FOV、分辨率、帧率上限、垂直同步 | M1 |
| 音频 | 命中音效开关 | M2 |

- 全部设置本地 JSON 持久化，启动自动加载。

### 4.8 训练任务库（2026-12-25 用户补充：不要只有一种模式）

| 任务 | 练什么 | 机制 | 阶段 |
|---|---|---|---|
| 静态网格 StaticGrid | 基础定位/点击精度 | 3 靶同屏，命中即换新位 | M1-03 已做 |
| 极速单靶 RapidSingle | 反应+快速确认 | 单靶限时 1.5s，超时过期换新并计数 | M1-05 |
| 大范围甩枪 WideFlick | 大幅拉枪 | 单靶交替出现在最左/最右边缘 | M1-05 |
| 多目标速点 Gridshot | 多目标快速点击（用户补充） | 6 靶同屏（直径 0.5，与其他项目一致；2026-12-25 用户反馈原 0.8 太大，M1-15 统一），命中即换新位，纯拼手速 | M1-07b |
| 跟枪 Tracking（动态靶） | 持续跟住移动靶 | 移动靶+跟靶时间统计 | **后期独立进阶地图**（2026-12-25 用户决定：新手打不到动态靶，本期不做） |
| 目标切换 Switching | 多靶间快速转移 | 指定顺序/随机切换 | M2 |
| Gridshot 等经典 | 综合速度 | 大靶密集快速点击 | M2 |

- 全部共用同一任务引擎：新增任务=加一份 TaskDefinition 配置（+少量模式逻辑），PSA 查找流程复用其中的标准任务。
- **轮次形态（2026-12-25 用户决定）**：不让用户选任务。一轮 = RoundDefinition 顺序串完全部静态项目，段间同帧自动切换，轮末出总结算（加权聚合+分项成绩）。M1-07 落地；**M1-07b 调整（用户反馈一轮偏长+要多目标速点）：4 段 × 15s = 60s**，顺序 静态网格→极速单靶→大范围甩枪→多目标速点。

### 4.9 UI 视觉升级计划（2026-12-25 用户补充；设计师拍板）

- **用户要求**：参考 Aim Lab 与现有练枪软件，但**风格必须不一样**，一眼能看出是不同的软件。
- **执行时机（设计师决定）**：M2 首批 M2-01，在 M1 独立 exe 之后。理由：M1 功能集已稳定，UI 重做涉及全部页面，功能冻结后做避免返工；先交付可用 exe。
- **视觉识别（设计师拍板，代号 GraphiteAmber「战术仪表」）**：
  - Aim Lab = 深蓝底 + 青蓝霓虹 + 圆角卡片；本软件 = **深石墨底（#14161A，无蓝调）+ 琥珀金主色（#FFB000）**，直角面板 + 1px 细边框 + 角标刻度，等宽大数字，准星/刻度线母题。暖灰次级文字（#8A8F98）；绿/红仅作数据语义（命中/失误）。
  - 功能逻辑参考 Aim Lab：首页"个人状态 + 开始按钮同屏"、任务卡片、局后即时数据反馈；借鉴 Kovaak's"少中间屏、不破坏节奏"（轮内自动串联 + 切换暂停正是此平衡）。
- **页面方向**：首页大卡片入口（图标 + 名称 + 最佳成绩 + 主 CTA）；结算页大号得分 + 分项条形图 + 六维能力图；历史页灵敏度收敛曲线 + 命中率趋势；对局 HUD 极简顶栏（倒计时/得分/命中率）；设置页分组面板。
- **技术路径**：OnGUI → uGUI（Canvas + TextMeshPro）逐页迁移；主题色/字号/间距统一 UiTheme 静态主题类（编译期常量，零运行时开销）；**中文显示（M2-01b0 定稿）**：编辑期 FontBake 烘焙静态 SDF 字体资产（雅黑 UiFont + Consolas NumberFont，字符集=全部脚本字符串字面量），Resources.Load 加载——运行时动态 OS 字体在 exe 内字形异常（用户反馈乱码），静态烘焙彻底规避；构建前导入 TMP Essential Resources（着色器/设置）；**热路径零 GC 红线不变**（TMP 数字格式化、对象池复用、事件驱动）。
- **拆分**：M2-01a 主题 tokens + 首页（已完成）/ M2-01b 结算页 + 图表 / M2-01c 历史曲线 + HUD / M2-01d 设置 + 查找页 / M2-01e 首页个人状态增强 + 导航 + 音效；每步用户 Play 验收。
- **详细施工图（2026-12-25 设计师落盘）**：`docs/UI_OPTIMIZATION_PLAN.md`——逐页目标设计（含线框/数据源/动效预算）、共享组件与图表技术路径（自定义 MaskableGraphic，零第三方）、四批派单计划 E/F/G/H（文件所有权互斥）、量化验收与风险。后续 UI 实现一律按此文件执行。

## 5. 里程碑

### M0 准备（拿到开工指令后启动）
- 拍板第 8 节待定项。
- 添加 Input System 包，验证团结引擎兼容性。
- 处理 manifest.json 本地包依赖 `file:../.codely-cli/...`（该目录已 gitignore，新克隆会断链，需移除或改可选）。
- 定目录结构规范；raw input 验证（无系统加速）。

### M1 灵敏度查找器 MVP（2026-12-25 完成，独立 exe 已交付）
- FPS 相机 + raw input + 灵敏度设置（DPI / cm/360 / FOV）。
- 2~3 个标准任务：Tracking（跟枪）/ Flick（甩枪）/ Switch（目标切换）。
- 指标引擎：命中率 + 落点偏移 + 过冲/欠冲 + 到位时间。
- PSA 双模式（快速/正常）+ 区间输出 + 过冲/欠冲提示。
- 结果输出：cm/360 + 游戏换算（M1 先做 CS2 / Valorant，Apex 等 M2 补充）。
- 页面：首页(导航) → 查找选择页 → 训练 HUD → 结果页；设置页（游戏配置/准心/小球颜色/画面）。
- 本地历史：用户档案 + 会话记录 + 设置持久化，重启后以上次结果为基线。

### M2 训练项目库与视觉升级
- **M2-01 UI 视觉升级（首批，详见 4.9）**：GraphiteAmber 战术仪表主题 + uGUI 迁移 + 图表/曲线。
- 项目扩充（Gridshot 等）、计分与完整历史曲线、游戏配置扩充（Apex 等）、靶子大小/色盲配色、命中音效。

### M3 平台化（远期）
- 自定义任务、排行榜/账号、数据分析 / AI 建议等 Aim Lab 式功能。

## 6. 验收标准（量化；画面/视觉效果一律交用户判定）

- raw input：相同物理位移、不同移动速度，视角转动一致（无加速）。
- cm/360 换算误差 < 1%。
- 灰盒场景本机帧率稳定 240 FPS+，帧时间无尖峰。
- 双模式流程完整跑通，结果可复现；快速模式总时长 ≤ 8 分钟。
- 落点偏移/过冲/欠冲统计正确：用合成轨迹数据做单元测试（进程内数据，不模拟物理鼠标）。
- 历史档案读写正确：重启后以上次结果为基线。

## 7. 风险与对策

| 风险 | 对策 |
|---|---|
| manifest 本地包依赖指向被 gitignore 的 .codely-cli | M0 移除或改可选 |
| 团结引擎包兼容性 | M0 先验证 Input System 版本 |
| PSA 主观偏差 | 客观指标辅助判断，支持重测 |
| 快速模式精度粗 | 明示精度差异，靠历史档案多次收敛 |
| 高轮询率鼠标（2kHz+）输入异常 | M1 专项测试 |
| GPL 传染 | 不复制 LibreAim 代码，仅参考思路 |

## 8. 待拍板清单

1. 平台：Windows 原生（推荐）还是浏览器？
2. 现有团结引擎项目：保留继续（推荐）？
3. 渲染管线：Built-in（推荐）还是 URP？

（原"M1 形态"已由用户明确：区间输出 + 数据分析提示 + 用户区间内自选，见第 4 节。）

## 9. 进度记录（ append-only ）

- 2026-12-24：完成技术选型调研（Unity/团结 vs Godot 4 vs Web；结论 Unity，Aim Lab 本尊即 Unity）；建立本计划；待拍板。
- 2026-12-24 23:43：用户补充产品需求（落点多维分析、区间输出、过冲/欠冲提示、快速/正常双模式、历史档案跨次收敛），已纳入第 4 节与 M1；M1 形态随之确定。
- 2026-12-24 23:50：用户补充 UI 需求（首页导航跳转、设置页：游戏配置先做 CS2/Valorant、准心样式、小球颜色），已纳入 4.6/4.7 与 M1/M2。
- 2026-12-25 00:00：确定分工——总设计师（本 agent）只写设计与 spec、派单、审查，不写代码；实现由子 agent 完成，模型指定 Deepseek v4.1-flash。建立 docs/ARCHITECTURE.md、docs/CONVENTIONS.md、docs/specs/M0-01-工程准备.md；M0 派单实现。
- 2026-12-25 00:10：M0 由子 agent（Deepseek v4.1-flash，环境可用已验证）实现、设计师审查通过并提交：inputsystem 1.7.0 已从 packages.tuanjie.cn 解析、activeInputHandler=2（Both）、4 个 asmdef + SensitivityMath + 9 个冒烟单测 + .editorconfig。**单测尚未运行**：编辑器占用工程无法 batchmode；待用户重启编辑器（输入设置生效）后在 Test Runner 跑 EditMode 验证。M0 验收差这一步。
- 2026-12-25 00:09：用户关闭编辑器后设计师跑 batchmode 验收，**EditMode 9/9 通过，M0 验收完成**。踩坑修复：①环境同时存在 https_proxy/HTTPS_PROXY 大小写重复变量致 Bee 编译崩溃（假"compiler errors"），子进程 env -u 去除；②Unity 拒绝 .cache 点目录作输出路径，改 TestResults/（已 gitignore）。M1-01 spec 已就绪并派单。
- 2026-12-25 00:13：M1-01 由子 agent 实现、设计师审查并 batchmode 验收：**EditMode 14/14 通过**；AimArena 灰盒场景与靶材质自动生成。踩坑：asmdef 不自动引用包程序集，Engine 需显式引用 Unity.InputSystem（首轮 CS0234，已修复并写入 ARCHITECTURE/spec）。**待用户手感验收**：打开 AimArena 场景 Play，验证无加速/无平滑/俯仰不翻转。
- 2026-12-25 00:24：用户手感反馈：视角转动正常，但无准心、点击无反馈、转视角时靶子大小观感变化明显。诊断：垂直 FOV 90°≈水平 121° 超广角边缘拉伸 + 方块靶轮廓随角度变化；准心/命中本属后续任务，提前补。M1-02 spec 落地：FovMath 水平 FOV 换算（默认 106°≈CS2）、球靶、Target 命中闪白、Shooting 中心射线判定+计数、OnGUI 临时准心+命中统计。子 agent 实现、设计师审查、batchmode **22/22 通过**、AimArena 重建。**待用户复验**：准心/点击闪白/计数/靶子大小观感。
- 2026-12-25 00:37：用户复验 M1-02 通过（准心/命中正常），新反馈：转视角有拖影（用户屏为卓威 600Hz TN）。诊断：①默认画质 Ultra vSyncCount=1 锁帧；②系统当前输出刷新率仅 120Hz（已提醒用户 Windows 设 600Hz）。M1-02b 落地：PerformanceSettings 运行时关垂直同步/不限帧/MSAA4，Crosshair 加 FPS 计数（0.25s 窗口）。子 agent 实现、设计师审查、batchmode **22/22 通过**、场景重建。**待用户复验**：Windows 刷新率设 600Hz 后看 FPS 数值与拖影改善。
- 2026-12-25 00:45：用户确认拖影显著改善；立长期约束"效率/延迟优先"（写入 ARCHITECTURE §6 与项目记忆：每份 spec 必须含热路径零 GC/无平滑/事件驱动/对象池约束与量化验收）。M1-03 任务引擎落地：TaskScoring/SessionResult(Pure)+TaskDefinition(SO)/TargetSpawner(对象池)/TaskRunner(状态机+60s 倒计时+到位时间统计)，Target/Shooting/Crosshair/SceneSetup 修订，StaticGrid.asset 生成。子 agent 实现、设计师审查、batchmode **31/31 通过**。**待用户 Play 验收**：随机靶/同帧重生/倒计时/结算文案。
- 2026-12-25 00:56：用户 Play 反馈靶子堆叠。M1-03b 防重叠落地：Pure SpawnSampler 拒绝采样（外部 Random 可复现、守卫齐全）+ TargetSpawner 缓存占位数组零 GC 接入，球心距≥1.5×直径，SpawnAll 先隐藏再逐个摆位避免假占位。子 agent 实现、设计师审查、batchmode **41/41 通过**。**待用户复验**：靶子不再堆叠。
- 2026-12-25 01:11：M1-04 指标分析落地（灵敏度推荐核心数据链路）：Pure MetricsAnalyzer（过冲=误差符号翻转+噪声阈值、欠冲=停滞→高速再启动、落点=误差模长/角半径钳制）+ SessionMetrics；Engine MetricsRecorder 预分配缓冲逐帧采样（零GC）、命中事件结算（Respawn 前）、会话聚合；SessionResult/TaskRunner/Crosshair/SceneSetup 接线，结算新增过冲率/欠冲率/平均落点。子 agent 实现、设计师审查、batchmode **56/56 通过**、场景重建。**待用户 Play 验收**：故意过冲/欠冲打靶看比率是否响应。
- 2026-12-25 01:30：用户补充三点：①结算要跳转独立页面分块提示（M1-06）；②不要只有一种模式，要多任务类型（M1-05，任务库总结入 4.8）；③首页已有计划（4.6），忽略。M1-05 多任务模式落地：TaskMode/FlickSpawn(Pure)、极速单靶限时 1.5s 过期计数、大范围甩枪左右边缘交替、键盘 1/2/3 选任务、Restart/BackToIdle、光标锁控制（SetLocked + PlayerLook 守卫）、池按容量建一次跨任务复用；踩坑：Editor asmdef 需显式引用 Pure（CS0234 一行修复）。batchmode **65/65 通过**。M1-06 分块结算页落地：Pure ResultAdvisor 六块文案+四分支建议（8 单测）、UI ResultsPage 全屏 OnGUI 结算页（文案每局构建一次、固定 Rect、再来一局/返回选择按钮）、Crosshair Finished 隐藏。batchmode **73/73 通过**、场景重建。**待用户 Play 验收**：1/2/3 选任务、极速单靶过期、甩枪左右交替、结算页分块文案与按钮。
- 2026-12-25 01:59：用户再定两条：①本期不做动态目标（新手打不到，后期独立进阶地图）；②取消任务选择，一轮自动串完全部项目。M1-07 轮次流程落地：RoundDefinition(标准轮=静态网格→极速单靶→大范围甩枪，各30s共90s)、TaskRunner 轮次状态机（空格开局、段间同帧切换光标保持锁定、分段结算预分配数组、RoundAggregator 按Hits/EngagementCount加权聚合）、ResultAdvisor.BuildRound 分项成绩块、结算页第七块+轮名标题（子 agent 主动上报标题缺口，设计师补 CurrentRoundName 修复）。键盘 1/2/3 选择移除。子 agent 实现、设计师审查、batchmode **90/90 通过**、场景重建、三资产时长=30 核对无误。**待用户 Play 验收**：空格开局→三段自动流转→总结算页分项成绩→再来一局。
- 2026-12-25 02:17：用户确认"逐轮变灵敏度"即 PSA 查找（计划已有，M1-08 待做）；批准**多 spec 多 agent 并行**工作流（文件所有权互斥、公共文件每批只归一家、编译测试提交仍串行）。用户再定：①一轮 90s 偏长→**4 段×15s=60s**；②新增**多目标速点 Gridshot**（6 大靶同屏、直径 0.8、命中即换，复用 Grid 模式零新逻辑）。并行批 A 四份 spec 同时派单（均 Deepseek v4.1-flash）：M1-08a PsaEngine 收敛算法（Quick 3轮±7.5% / Normal 7轮±2.5%，单值测试=一个标准轮60s，快速总时长~6min/正常~14min）；M1-09a DataModels+PersistenceService（settings/profile/history 三 JSON、容错读、原子写）；M1-10a GameProfiles（cs2/valorant yaw+推荐FOV+换算入口）；M1-07b SceneSetup 四段15s+Gridshot+池容量6。实现者主动上报设计师 spec 锚点算错（PSA 7轮全选high 末轮 base 应为 127.6365 非 92.857），核实修正——并行审查流程运转正常。batchmode 首跑 139/140 暴露第二处设计师锚点错（Quick 末区间应为 46.25/53.75=±7.5%），派原 agent 修测试后复跑 **140/140 通过**；场景重建、StandardRound 四段/四任务 15s/Gridshot 6靶0.8/池容量6 逐项核对无误，统一提交（9144f64）。**待用户 Play 验收**：空格开局→[x/4] 四段 60s→第四段 6 大靶速点→总结算四分项。下一批：M1-08b PSA 流程编排（FinderController 接 TaskRunner，逐轮换灵敏度）+ 首页/设置页 UI。
- 2026-12-25 02:46：用户两条设计指令入 ARCHITECTURE §7：①页面一律面板分区（多面板网格，禁整页逐行文字）；②场景封闭房间、靶贴正面一面墙。并行批 B 三 agent 同时施工（文件所有权互斥）：M1-08b PSA 流程编排（FinderController 全事件驱动状态机 Inactive/Testing/Compare/Done，TaskRunner 追加 RoundFinished 事件+UiSuppressed；低/高档各跑一整轮 60s 同帧切换，Compare 左右面板对比选档，Done 区间+CS2/Valorant 换算+保存档案/历史）；M1-11 首页（四按钮：快速/正常查找、自由训练、设置）+设置页（2×2 面板：游戏灵敏度/准心三样式六色/靶色/画面，持久化即时应用）+结算页重做 3×2 面板网格（Pure ResultPanels 六面板文案+7 单测）+Crosshair.ApplySettings+TargetSpawner.SetTargetColor（运行时材质实例不污染资产）；M1-07c 封闭房间六面体（16×12×5，房间 cube 关阴影投射保光照）+靶贴墙（spawnDistance 7.7/7.55=半径+0.05 间隙）+批 B 接线。设计师审查抓一处时序风险：SettingsPage.Start 应用持久化灵敏度可能被 PlayerLook.Start 默认值覆盖→改首帧 Update 应用（派原 agent 修复）。batchmode **147/147 通过**、场景重建、13 个 MonoBehaviour 与资产逐项核对无误。**待用户 Play 验收**：首页→快速查找全流程（自动换灵敏度→对比选档→区间保存）、设置页改准心/靶色/FOV、封闭房间墙面靶观感。
- 2026-12-25 03:04：并行批 C 历史档案闭环（用户指令继续派多 agent，3 个 Deepseek v4.1-flash 同时施工，跨任务 API 契约在三份 spec 中逐字固定）：M1-12a Pure HistoryAnalysis 七方法（最新选定/计数/最新查找区间/近 N 局命中率/最高分/近期记录，全 null 安全）+21 单测；M1-12b TrainingHistoryWriter 训练轮末自动追加历史（全事件驱动无 Update，查找期间 IsActive 静默跳过防重复写）+SessionRecord.playedCmPer360（本局实际 cm/360，旧 JSON 兼容）+FinderController 基线回退链 历史最新 chosen→档案→51.95（ARCHITECTURE §4 落地）+SceneSetup 挂接；M1-12c HistoryPage 面板化历史页（三统计面板：累计局数/最新推荐区间含双游戏换算/近期状态 + 8 行×5 列记录列表 + 返回首页；字符串只在 Open 构建一次、OnGUI 零 GC、空格开局自动关页）+HomePage 第 5 按钮「历史成绩」。设计师审查通过（设置页写盘前有 dpi>0/sens>0 校验闸，非法值仅手改文件可达，属范围外）。batchmode **168/168 通过**、场景重建、15 个 MonoBehaviour/TrainingHistoryWriter 双引用/HUD 六 UI 组件/四任务资产 15s 逐项核对无误。**新踩坑：-runTests 不得与 -quit 同用**——quit 使编辑器加载完成即退出、测试框架不接管（症状：exit 0 但无结果 XML、日志无 Running tests；两次空跑后对比批 B 命令定位），去掉 -quit 复跑通过；-executeMethod 重建场景仍需 -quit。**待用户 Play 验收**：①首页五按钮；②自由训练一局→历史成绩页出现新记录（模式/命中率/得分/cm/360）；③查找保存后历史页「最新推荐区间」面板更新；④再次查找以上次结果为基线（跨次收敛）。下一步：独立 exe 构建（M1 收尾）。
- 2026-12-25 03:20：用户三条指令：①查找切换灵敏度处加「点击鼠标继续」提示；②UI 优化计划参考 Aim Lab 但**风格必须不同**（体现是不同软件）；③**设计师全权授权**——决定每一件事、不再询问用户、自主推进直到项目完成。并行批 D 三 agent（M1-13a/b/c，Deepseek v4.1-flash）：Pure FinderPrompts 暂停文案+12 单测；FinderController 追加 WaitingContinue 状态——低→高档轮、Compare 选档后两处同帧自动切换改为暂停，ContinueNextRound() 才应用下一档灵敏度开跑，0.3s 防误触（防轮末最后一发点击跳过提示）；FinderPage 全屏暂停面板（轮次进度+大号下一档灵敏度预告+点击任意处继续+放弃查找）。设计师拍板 UI 视觉识别 **GraphiteAmber「战术仪表」**（深石墨 #14161A+琥珀金 #FFB000、直角面板+刻度角标、等宽大数字）——功能逻辑参考 Aim Lab（首页即开始/局后即时反馈）但视觉完全独立，入 PLAN 4.9，M2 首批（exe 之后）执行。batchmode **180/180 通过**、无新组件不需重建场景。**待用户 Play 验收**：快速查找→低档轮末出暂停面板→点击继续高档→选档后再暂停→下一轮。下一步：M1-14 独立 exe（M1 收尾）。
- 2026-12-25 03:22：**M1-14 独立 exe 完成，M1 收尾**：子 agent 实现 BuildScript.BuildWindows（Editor 构建入口：场景列表仅 AimArena、1920×1080 无边框全屏、productName FPSFindSensitivity、失败抛异常）；设计师 batchmode -executeMethod 构建成功，产物 FPSFindSensitivity/Build/FPSFindSensitivity/（exe+Data 约 110MB，Build/ 已 gitignore）。**M1 全部功能项落地**：raw input/相机/水平FOV、靶子命中+准心、帧率拖影优化、任务引擎+防重叠、落点/过冲/欠冲指标、四段×15s 轮次（含 Gridshot）、PSA 双模式查找+区间输出+切换暂停（点击继续）、首页/设置/历史/结算面板化、本地持久化+跨次收敛、独立 exe。单测 180/180。下一步 M2-01 UI 视觉升级（GraphiteAmber；uGUI+TMP 迁移，包已就绪 textmeshpro 3.0.9 / ugui 1.0.0；需先导入 TMP Essential Resources 保证 exe 内字体可用）。
- 2026-12-25 03:30：批 F（M2-01 UI 视觉升级第一步）完成，2 agent 并行：M2-01a1 UiTheme GraphiteAmber 主题（深石墨 #14161A + 琥珀金 #FFB000 tokens + 运行时微软雅黑动态 TMP 中文字体）+ HomePage uGUI 重写（Awake 自建 Canvas/按需 EventSystem、五按钮语义不变、Update 零 GC 可见性切换、OnDestroy 清理自建对象）+ UI asmdef 加 Unity.TextMeshPro 引用；M2-01a2 TmpSetup 导入入口。设计师验收修三坑：①TMP_Settings.defaultFontAsset 是静态属性（spec 参考代码笔误，派原 agent 修复）；②asmdef 与脚本同批改→首轮编译用旧引用缓存报 CS0246，复跑自动恢复；③**AssetDatabase.ImportPackage 在 batchmode 静默不执行**（依赖编辑器 UI 循环）→改确定性方案：tar 解包 unitypackage 按 pathname 还原 asset/asset.meta（32 个资源）后 Unity 正常导入。180/180 通过、exe 重打成功（~112MB，含 TMP 资源与新首页，Data/Managed/resources.assets 时间戳核对落盘）。**待用户 Play 验收**：首页 GraphiteAmber 新视觉（深石墨底+琥珀金刻度条）、中文显示、五按钮功能不变。下一步：M2-01b 结算页 uGUI + 图表。
- 2026-12-25 14:25：用户要求制定页面 UI 优化计划任务（参考 Aim Lab/Kovaak's，后续按计划实现）。设计师调研两家 UI 模式（Aim Lab 首页个人状态+开始同屏/任务卡片带最佳成绩/局后六维图+趋势分析；Kovaak's 少中间屏/基准条带阈值）并盘点六页现状，落盘 **docs/UI_OPTIMIZATION_PLAN.md**：逐页目标设计（首页个人状态+主CTA卡片 / HUD 顶栏+分段刻度+段间横幅 / 结算大得分+六维雷达+分项条形 / 查找四态+区间标尺 / 历史收敛曲线+命中率趋势 / 设置滑块+准心实时预览+恢复默认）、全局动效预算与音效（程序化生成）、图表走自定义 MaskableGraphic 零第三方、四批派单计划 G/H/I/J（文件所有权互斥+API 契约固定，编号续接历史批 F）、量化验收（零GC/240FPS/同帧反馈/动效可跳过）。PLAN 4.9 同步引用。对局暂停菜单列 M2-02 不在本轮。下一步：按批 G 写 spec 派单（ChartMath + 结算页图表）。
- 2026-12-25 15:05：用户反馈①exe 中文乱码②每轮重新开始+多目标项目统一小球（入计划）。并行批 G 四 agent（Deepseek v4.1-flash，文件所有权互斥）：**G0 修乱码**——根因=运行时动态 OS 字体链路打包后不可靠；定稿编辑期 FontBake.BakeUiFonts 烘焙静态 SDF（字符集=扫全部脚本字符串字面量 403 字符；雅黑 UiFont 2048² 多图集 + Consolas NumberFont 1024²），UiTheme Resources.Load 优先+动态兜底，新增 NumberFont/HitGreen/MissRed/IntervalBand/FontBig/FontHero；烘焙四坑修复（GlyphRenderMode 命名空间 TextCore.LowLevel / 导入器类名 TrueTypeFontImporter / OS 字体无 Include Font Data→临时导入系统字体文件 / TryAddCharacters 拒绝 Static→先 Dynamic 加字形再转 Static）。**G1** ChartMath（雷达六维/条形归一化/IntervalTicks nice-number）+26 单测。**G2** 结算页 uGUI 重做：72px 大得分 count-up 500ms 可跳过 + 3×2 指标面板 + 六维雷达图 + 分项条形图 + 建议面板 + 新纪录角标 + 双按钮（BarChart/RadarChart 自定义 MaskableGraphic 零堆分配，语义不变式九条逐项审查通过）。**M1-15** 每轮开局视角回正（PlayerLook.ResetView→TaskRunner.BeginRound，查找/训练/空格全路径生效）+ Gridshot 靶径 0.8→0.5 与其他项目统一（含 SceneSetup 创建分支）。设计师集成：UI asmdef 补 Unity.InputSystem 引用。**CONVENTIONS §8 任务完成标准步骤落盘**（用户要求规范化：施工图→派单→实现报告→审查→batchmode 单测→资产置备→统一提交→用户 Play 验收）。batchmode **206/206 通过**、烘焙零缺字形（UiFont 8.6MB/NumberFont 2.15MB）、场景重建 _look 接线核对、exe 重打 **117MB**（构建报告确认字体入包 UiFont 4MB/NumberFont 1MB）。**待用户 Play 验收**：①exe 中文正常显示（首页/结算）；②自由训练一局→新结算页（大得分滚动/雷达图/分项条形/新纪录角标）；③每轮开局视角回正面向靶墙；④Gridshot 小球与其他项目一致。下一步：批 H（UiKit + HudBar + 历史曲线）。
- 2026-12-25 19:57：批 H（M2-01c HUD+历史）完成，3 agent 并行（Deepseek v4.1-flash，文件所有权互斥）：**c1 UiKit 共享构建器**（CreateRect/Image/Text/Number/Panel(Outline 边框)/Button(三态)/Canvas/EnsureEventSystem，仅构建期调用，后续批 I/J 复用）；**c2 HudBar 对局 HUD**（左上 4 段刻度块+任务名 / 顶部中央 mm:ss 倒计时最后 3s 琥珀↔红 2Hz 告急脉冲 / 右上得分·命中率命中 100ms 缩放脉冲 / 右下 FPS / Idle 底部开局提示 / 段间 1s 横幅淡出不暂停不全屏；TaskRunner 新增 SegmentStarted(int) 事件 BeginSegment 末尾触发，全事件驱动零轮询）+ Crosshair 瘦身（只留准心绘制+命中闪白，统计职责迁 HudBar）+ SceneSetup 挂接；**c3 历史页 uGUI 重做**（三统计面板保留 + 灵敏度收敛曲线（查找局带半透明区间带）+ 命中率趋势（近 10 局均值虚线）双 LineChart 面板 + 8 行记录 + 返回；Pure HistoryAnalysis.RecentSeries/HistoryPoint 曲线序列 + 15 单测；LineChart 自定义 MaskableGraphic 折线+区间带+均值虚线，OnPopulateMesh 零堆分配）。batchmode **221/221 通过**、字体重烘焙 412 字符零缺字形、场景重建 16 组件（HUD 7 UI 组件含 HudBar）、exe 重打 117MB（Data 19:56 落盘；安全策略事后误报拦截，只读核查产物完整）。**待用户 Play 验收**：①对局 HUD（分段刻度/倒计时/得分命中率/段间横幅/命中脉冲）；②历史页双曲线（多打几局后看收敛趋势）；③准心/闪白不受影响。下一步：批 I（设置页滑块+准心预览 / 查找页四态 uGUI+区间标尺）。
- 2026-12-25 20:23：批 I（M2-01d 设置+查找）完成，3 agent 并行（Deepseek v4.1-flash，文件所有权互斥）：**d1 UiKit 控件扩展**（CreateSlider 轨道+琥珀填充+手柄 / SegmentedControl 分段选择 / SwatchRow 色块行 Outline 选中 / TMP_InputField 数值框 / Toggle 开关 / StylePrimary 主按钮琥珀底深色字，SetSelected 零分配）；**d2 设置页 uGUI 重做**（2×2 面板：游戏分段+DPI/灵敏度输入框±步进+cm/360 大数字联动+应用按钮语义不变 / 准心样式分段+色块+臂长滑块+**CrosshairPreview 实时预览**（MaskableGraphic 放大 3 倍同公式，圆环 cos/sin 静态预计算）/ 靶色色块+**预览球**（64×64 圆形 Sprite 一次性生成）/ FOV 滑块即时生效+垂直同步开关+帧率分段（不限/240/360/600）；**每面板恢复默认+差异琥珀点**；Open/取消/首帧 Update 应用时序/ApplyAll null 守卫全保留，控件同步 WithoutNotify 防回调风暴）；**d3 查找页 uGUI 四态**（Testing 横幅+轮次圆点进度 / WaitingContinue 全屏暂停 56px 下一档大数字+基线对照+点击继续脉冲提示（全屏透明按钮，放弃按钮射线优先）/ Compare 双面板+**中央逐指标差值条**（优侧琥珀着色+差值数字，CompareDiffs 归一化正=高档优）/ Done **IntervalRuler 区间标尺**（ChartMath.IntervalTicks 刻度+琥珀区间带+中心刻度+当前三角标记+9+2 标签池复用）+中心大数字+CS2/Valorant 换算面板+保存主按钮；FinderPrompts 扩展 13 成员+23 单测，既有三成员/12 单测不动）。设计师审查抓一处隐患：分段按钮 ColorTint 会在指针离开时重置选中琥珀底→改 transition=None（派原 agent 修）；三处 spec 枚举笔误修正（TextAlignmentOptions.Center / ContentType.IntegerNumber/DecimalNumber，TMP 3.0.9 真实成员名）。Score 为 int（spec 锚点 123.6 笔误，agent 正确改用 124）。batchmode **244/244 通过**、字体重烘焙 420 字符零缺字形、exe 重打 117MB（Data 20:21 落盘；安全策略又一次事后误报拦截，只读核查产物完整）。本批无新场景组件不需重建场景。**待用户 Play 验收**：①设置页滑块/分段/准心实时预览/靶色预览球/恢复默认+琥珀点；②查找页四态（横幅圆点/暂停大数字/对比差值条/区间标尺）。下一步：批 J（首页增强个人状态+主CTA / Sfx 音效 / UiNav ESC 导航，M2-01 收尾）。