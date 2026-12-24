# M2-01a2 TMP Essential Resources 导入入口（Editor）

> 批次 F 并行任务之二。与 M2-01a1（UiTheme/HomePage）无文件交集。
> 背景：uGUI+TMP 迁移后，exe 内必须有 TMP 着色器与 TMP Settings（默认字体无 CJK，中文字体由 UiTheme 运行时从系统雅黑创建，但着色器/设置仍依赖 Essential Resources）。

## 1. 目标

提供 Editor 静态方法，batchmode 下一键导入 TextMeshPro Essential Resources 到 Assets/TextMesh Pro/。
设计师以 `-executeMethod FPSFind.Engine.Editor.TmpSetup.ImportTmpEssentials` 执行；导入产物由设计师审查提交。

## 2. 开工前必读

1. 本任务书
2. docs/CONVENTIONS.md
3. FPSFindSensitivity/Assets/_Project/Scripts/Engine/Editor/BuildScript.cs（同程序集写法范本）
4. FPSFindSensitivity/Packages/manifest.json（只读，确认 com.unity.textmeshpro 3.0.9 在列）

## 3. 文件所有权（互斥，越界即违规）

只允许新增一个文件：FPSFindSensitivity/Assets/_Project/Scripts/Engine/Editor/TmpSetup.cs。
不得改 BuildScript、SceneSetup、asmdef、manifest、UI、docs。**不执行导入**（设计师集中跑）。

## 4. 实现契约

```csharp
using UnityEditor;
using UnityEngine;

namespace FPSFind.Engine.Editor
{
    /// <summary>TMP Essential Resources 导入入口（M2-01a2）：batchmode -executeMethod 调用。</summary>
    public static class TmpSetup
    {
        private const string PackagePath = "Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage";

        public static void ImportTmpEssentials()
        {
            if (!System.IO.File.Exists(PackagePath))
            {
                throw new System.Exception("找不到 TMP 资源包：" + PackagePath);
            }
            // 非交互导入（batchmode 安全）：TMP Settings/字体/着色器进 Assets/TextMesh Pro/
            AssetDatabase.ImportPackage(PackagePath, false);
            AssetDatabase.Refresh();

            var settings = Resources.Load<TMPro.TMP_Settings>("TMP Settings");
            if (settings == null)
            {
                throw new System.Exception("导入后未找到 TMP Settings（Resources/TMP Settings），请检查导入结果");
            }
            Debug.Log("TMP Essential Resources 导入完成，默认字体：" + (settings.defaultFontAsset != null ? settings.defaultFontAsset.name : "无"));
        }
    }
}
```

要点：
- 失败抛异常（batchmode 退出码非 0）。
- Editor asmdef 已含 UnityEditor 引用；TMPro 类型在 Editor 程序集可用需确认——若 FPSFind.Engine.Editor.asmdef 未引用 Unity.TextMeshPro，**允许在该 asmdef 的 references 追加 "Unity.TextMeshPro"**（这是本任务唯一可改的第二文件，其余不动）。
- 语法引号 ASCII 直引号；注释中文。

## 5. 约束

- 不 git 提交、不改 docs/PLAN/规则文件、不跑 Unity/不执行导入（设计师集中执行）、不创建 .meta。
- spec 歧义或与现有代码冲突：停下报告，不要猜。

## 6. 最终回复格式

改动文件清单、契约符合性确认、asmdef 是否需改及结果、遇到的问题（如有）。