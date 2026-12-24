# M1-14 独立 exe 构建入口（M1 收尾）

> 批次 E。单任务单 agent。构建执行由设计师集中跑 batchmode，实现者只写构建入口代码。

## 1. 目标

提供 Editor 静态构建方法，一键打出 Windows 独立 exe（脱离编辑器运行）。
产物路径：FPSFindSensitivity/Build/FPSFindSensitivity/FPSFindSensitivity.exe（Build/ 已 gitignore）。

## 2. 开工前必读

1. 本任务书
2. docs/ARCHITECTURE.md §6（性能红线：运行时画面由 PerformanceSettings 组件接管，构建侧不动 QualitySettings）
3. docs/CONVENTIONS.md
4. FPSFindSensitivity/Assets/_Project/Scripts/Engine/Editor/SceneSetup.cs（同程序集写法范本：命名空间 FPSFind.Engine.Editor、Editor 工具风格）
5. FPSFindSensitivity/Assets/_Project/Scripts/Engine/Editor/FPSFind.Engine.Editor.asmdef（只读，确认已含 UnityEditor 引用，不需改）

## 3. 文件所有权（互斥，越界即违规）

只允许新增一个文件：FPSFindSensitivity/Assets/_Project/Scripts/Engine/Editor/BuildScript.cs。
不得改 SceneSetup、asmdef、manifest、ProjectSettings、场景、docs。
（PlayerSettings 的修改只发生在构建方法运行时，不手改 ProjectSettings 资产文件。）

## 4. 实现契约

命名空间 FPSFind.Engine.Editor，静态类 BuildScript，公开静态方法 `BuildWindows()`（设计师以 `-executeMethod FPSFind.Engine.Editor.BuildScript.BuildWindows` 调用）：

```csharp
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FPSFind.Engine.Editor
{
    /// <summary>独立 exe 构建入口（M1-14）：batchmode -executeMethod 调用，产物 Build/（已 gitignore）。</summary>
    public static class BuildScript
    {
        private const string ScenePath = "Assets/_Project/Scenes/AimArena.unity";

        public static void BuildWindows()
        {
            // 构建场景列表只含 AimArena（写入 EditorBuildSettings，供 BuildPlayer 与后续打包一致）
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.productName = "FPSFindSensitivity";
            PlayerSettings.companyName = "FPSFind";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            // 无边框全屏：兼容 alt-tab，Windows 10+ flip-model 延迟与独占全屏基本一致
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground = false;
            PlayerSettings.resizableWindow = false;

            // Application.dataPath = <工程>/Assets → ../Build = <工程>/Build（已 gitignore）
            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../Build/FPSFindSensitivity/FPSFindSensitivity.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });

            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception("构建失败：" + report.summary.result + "，错误数 " + report.summary.totalErrors);
            }
            Debug.Log("构建成功：" + output + "，总大小 " + report.summary.totalSize + " 字节");
        }
    }
}
```

要点：
- 不改脚本后端（保持工程默认 Mono）、不动 QualitySettings/URP、不加 Development 选项。
- 失败必须抛异常（batchmode 退出码非 0），成功 Debug.Log 产物路径。
- 语法引号一律 ASCII 直引号；注释中文。

## 5. 约束

- 不 git 提交、不改 docs/PLAN/规则文件、**不执行构建/不跑 Unity**（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 6. 最终回复格式

改动文件清单、契约符合性确认、遇到的问题（如有）。