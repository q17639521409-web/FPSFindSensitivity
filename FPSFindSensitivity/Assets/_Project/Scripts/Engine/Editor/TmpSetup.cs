using UnityEditor;
using UnityEngine;

namespace FPSFind.Engine.Editor
{
    /// <summary>TMP Essential Resources 导入入口（M2-01a2）：batchmode -executeMethod 调用。</summary>
    public static class TmpSetup
    {
        private const string PackagePath = "Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage";

        /// <summary>非交互导入 TMP Essential Resources 并校验 TMP Settings，失败抛异常使 batchmode 退出码非 0。</summary>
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
            // defaultFontAsset 在 TMP 3.0.9 中是静态属性，须经类型名访问
            Debug.Log("TMP Essential Resources 导入完成，默认字体：" + (TMPro.TMP_Settings.defaultFontAsset != null ? TMPro.TMP_Settings.defaultFontAsset.name : "无"));
        }
    }
}