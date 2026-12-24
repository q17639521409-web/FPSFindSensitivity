# FPSFindSensitivity 项目计划

> 约定：本文件是阶段性内容（进度、决策、调试结论）的唯一载体，随迭代持续更新并 git 提交。
> AGENTS.md / CODEBUDDY.md 只存放长期有效的项目规则，不写进度。

## 1. 项目定位

- 一句话：FPS 灵敏度查找工具，后期扩展为 Aim Lab 式多训练项目平台。
- 核心卖点：用 PSA 方法（Perfect Sensitivity Approximation，7 轮低/高对比、区间逐轮收敛）帮用户找到最佳灵敏度；训练项目数据驱动、可持续扩充。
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
| 任务系统 | ScriptableObject 数据驱动任务配置，新增项目=加配置 | 计划 |
| 数据存储 | 本地 JSON（M1）；需要时升级 SQLite（M2+） | 计划 |

## 3. 架构（五层 + 查找流程）

```
输入层   raw input / DPI / cm/360 / 游戏灵敏度换算 / FOV 设置
核心层   FPS 相机 / 靶子生成与运动 / 命中判定 / 计时计分
任务层   TaskDefinition(ScriptableObject)：靶子大小/数量/运动规则/时限/计分公式
数据层   每局指标（命中率、过冲/欠冲、跟靶时间）→ 本地存储 → 历史曲线
UI 层    主菜单 / 设置 / 训练 HUD / 结果页
Finder   PSA 流程控制器：复用任务层标准任务，7 轮比较收敛，输出推荐灵敏度
```

关键原则：第一天就把训练项目做成数据；PSA 查找器只是一个特殊任务流程，前期任务后期全部复用。

## 4. 里程碑

### M0 准备（拿到开工指令后启动）
- 拍板第 7 节待定项。
- 添加 Input System 包，验证团结引擎兼容性。
- 处理 manifest.json 本地包依赖 `file:../.codely-cli/...`（该目录已 gitignore，新克隆会断链，需移除或改可选）。
- 定目录结构规范；raw input 验证（无系统加速）。

### M1 灵敏度查找器 MVP
- FPS 相机 + raw input + 灵敏度设置（DPI / cm/360 / FOV）。
- 2~3 个标准任务：Tracking（跟枪）/ Flick（甩枪）/ Switch（目标切换）。
- PSA 7 轮流程 + 客观指标采集（命中率、过冲/欠冲、跟靶时间）。
- 结果输出：cm/360 + 热门游戏换算（CS2 / Valorant / Apex）。

### M2 训练项目库
- 项目扩充（Gridshot 等）、计分与历史成绩、游戏配置文件库、设置持久化。

### M3 平台化（远期）
- 自定义任务、排行榜/账号、数据分析 / AI 建议等 Aim Lab 式功能。

## 5. 验收标准（量化；画面/视觉效果一律交用户判定）

- raw input：相同物理位移、不同移动速度，视角转动一致（无加速）。
- cm/360 换算误差 < 1%。
- 灰盒场景本机帧率稳定 240 FPS+，帧时间无尖峰。
- PSA 7 轮流程完整跑通，结果可复现。
- 每局指标正确记录、可回看。

## 6. 风险与对策

| 风险 | 对策 |
|---|---|
| manifest 本地包依赖指向被 gitignore 的 .codely-cli | M0 移除或改可选 |
| 团结引擎包兼容性 | M0 先验证 Input System 版本 |
| PSA 主观偏差 | 客观指标辅助判断，支持重测 |
| 高轮询率鼠标（2kHz+）输入异常 | M1 专项测试 |
| GPL 传染 | 不复制 LibreAim 代码，仅参考思路 |

## 7. 待拍板清单

1. 平台：Windows 原生（推荐）还是浏览器？
2. 现有团结引擎项目：保留继续（推荐）？
3. M1 形态：纯 PSA 引导、用户自选（推荐，开发量小）还是数据自动推荐？
4. 渲染管线：Built-in（推荐）还是 URP？

## 8. 进度记录（ append-only ）

- 2026-12-24：完成技术选型调研（Unity/团结 vs Godot 4 vs Web；结论 Unity，Aim Lab 本尊即 Unity）；建立本计划；待拍板。