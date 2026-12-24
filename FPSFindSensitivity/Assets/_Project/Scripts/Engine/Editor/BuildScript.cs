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