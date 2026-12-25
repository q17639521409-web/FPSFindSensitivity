# 编码规范（CONVENTIONS）

> 总设计师维护。实现者子 agent 必须遵守；审查以此为准。

## 1. 语言与命名
- C#；类型/方法/属性 PascalCase；局部变量/参数 camelCase；私有字段 `_camelCase`；接口 `I` 前缀。
- 命名空间与 asmdef 一致：`FPSFind.Pure` / `FPSFind.Engine` / `FPSFind.UI`。
- 公共 API 写 XML 文档注释（一句话即可）；注释只写"为什么"，不写"是什么"。

## 2. 分层纪律
- Pure 程序集禁止 `using UnityEngine`（asmdef `noEngineReferences: true` 强制）。
- 纯逻辑（换算/PSA/指标）必须可单测，不依赖引擎对象、不读文件、不取系统时间（时间由调用方传入）。
- 引擎层日志用 `UnityEngine.Debug`；Pure 层不打日志，用返回值/异常表达错误。
- 禁止静默 catch；异常要么处理要么上抛，不许吞。

## 3. 测试
- Unity Test Framework（NUnit），EditMode 测试放 `Assets/_Project/Tests/EditMode/`。
- 每个 Pure 模块交付必须带测试；命名 `Method_Scenario_Expected`。
- 测试数据用 ARCHITECTURE.md 的验证锚点；断言带容差说明。
- 只跑与改动相关的测试子集；全量测试仅在里程碑验收时跑。

## 4. 热路径
- Update/输入回调内禁止 LINQ、禁止 new 集合、禁止装箱；靶子等高频对象后续用对象池。

## 5. Git
- 提交信息简明中文；一个 spec 对应一组提交。
- 实现者子 agent **不执行 git commit**，由总设计师审查后统一提交。
- Library/Temp/Logs/.codely-cli 等已被 .gitignore 覆盖，不得入库。

## 6. 红线（摘自项目规则，违反即打回）
- 禁止模拟/控制物理鼠标键盘、抢焦点、窗口置前、全屏截图、有头浏览器。
- 写、改、删只在工作区内；外部路径只读。
- 禁止按进程名批量杀进程（taskkill /IM 等）。
- 不启动 Unity 编辑器 GUI；需要编辑器内操作时报告设计师，交用户执行。

## 7. 实现者工作纪律
- 只做 spec 范围内的事；spec 有歧义或超出范围，停下报告，不猜、不顺手改别的模块。
- 不修改 AGENTS.md / CODEBUDDY.md / PLAN.md / docs/（设计师专属）。
- 交付报告必含：改动文件清单、验收结果（测试输出或阻塞原因）、未尽事项。

## 8. 任务完成标准步骤（2026-12-25 用户要求规范化；设计师编排，每批一律走完）

1. **施工图**：设计师写 docs/specs/Mx-xx-*.md——目标、必读清单、文件所有权（互斥）、跨任务 API 契约逐字固定、测试锚点、性能红线、语义不变式。一次一份，歧义在 spec 内消解。
2. **派单**：子 agent 实现，模型 Deepseek v4.1-flash；可多 agent 并行（所有权无交集才可同批）；prompt 指明 spec 路径 + 所有权边界 + 契约 + 纪律。
3. **实现与报告**：agent 按 spec 编码，交付改动清单 + 契约自查 + 问题上报；不 commit、不跑 Unity、不改 docs。
4. **设计师审查**：git status 核对无越界改动；逐文件核对契约签名/语义不变式/零 GC 红线；发现偏差派原 agent 修复（spec 本身错则设计师先修 spec）。
5. **batchmode 单测**：`-runTests -testPlatform EditMode`（**不得带 -quit**）；`env -u https_proxy -u HTTPS_PROXY -u http_proxy -u HTTP_PROXY`；输出 TestResults/；核对 XML total/passed/failed 与日志 "Running tests" 确认真实执行。
6. **资产/产物置备（按需）**：新组件接线 → `-executeMethod SceneSetup.CreateAimArena`（带 -quit）重建场景并按序列化字段核对；新 UI 文案 → `-executeMethod FontBake.BakeUiFonts` 重烘字体；交付 exe → `-executeMethod BuildScript.BuildWindows` 重打并核对 Data/Managed/resources.assets 时间戳。
7. **统一提交**：设计师 git add -A + 中文提交信息（批次+内容+测试数）；PLAN.md 追加进度（append-only）；写工作区记忆日志。
8. **用户 Play 验收**：列出具体验收点（操作路径+预期现象）；画面/手感一律用户判定，agent 只报数据。反馈问题入 PLAN 排队或立即派单修复。