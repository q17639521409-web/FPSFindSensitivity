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