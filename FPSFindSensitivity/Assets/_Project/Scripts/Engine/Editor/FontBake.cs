using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace FPSFind.Engine.Editor
{
    /// <summary>静态 SDF 字体烘焙入口（M2-01b0）：编辑期烘焙到 Resources，消除 exe 对运行时 OS 字体链路的依赖。</summary>
    public static class FontBake
    {
        private const string ResourcesDir = "Assets/_Project/Resources";

        /// <summary>烘焙 UiFont（雅黑中文）与 NumberFont（Consolas 数字）到 Resources。设计师以 -executeMethod 调用。</summary>
        public static void BakeUiFonts()
        {
            // 步骤 1：字符集 = 全部脚本字符串字面量 + 可打印 ASCII，排序保证烘焙可复现
            string uiChars = CollectUiCharacters();
            string asciiChars = PrintableAscii();

            // 步骤 2：确保 Resources 目录存在
            if (!AssetDatabase.IsValidFolder(ResourcesDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            }

            // 步骤 3：UiFont 源按序取第一个存在的（黑体兜底）；中文全集用大图集多页
            string uiSource = FirstExistingFont("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/msyh.ttf", "C:/Windows/Fonts/simhei.ttf");
            BakeFont(uiSource, uiChars, 48, 5, 2048, true, ResourcesDir + "/UiFont.asset");
            // 步骤 4：NumberFont 仅可打印 ASCII，单页足够
            BakeFont("C:/Windows/Fonts/consola.ttf", asciiChars, 72, 6, 1024, false, ResourcesDir + "/NumberFont.asset");

            // 步骤 6：清理临时字体（静态资产自包含字形/图集，源字体引用仅编辑期用，删除不影响渲染与打包）
            AssetDatabase.DeleteAsset("Assets/_Project/FontsTemp");

            // 步骤 7：保存并报告两资产路径与字符数
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("字体烘焙完成: " + ResourcesDir + "/UiFont.asset (" + uiChars.Length + " 字符), "
                + ResourcesDir + "/NumberFont.asset (" + asciiChars.Length + " 字符)");
        }

        /// <summary>按序取第一个存在的系统字体文件；全不存在则抛异常（batchmode 退出码非 0）。</summary>
        private static string FirstExistingFont(params string[] paths)
        {
            foreach (var p in paths)
            {
                if (File.Exists(p)) return p;
            }
            throw new System.Exception("系统字体不可用: " + string.Join(" / ", paths));
        }

        /// <summary>扫描全部脚本的字符串字面量收集字符，并入可打印 ASCII 后排序（排序保证烘焙可复现）。</summary>
        private static string CollectUiCharacters()
        {
            var set = new HashSet<char>();
            // 匹配普通/插值字符串的引号段（含转义序列）
            var literalRegex = new Regex(@"""(?:[^""\\]|\\.)*""");
            foreach (var file in Directory.GetFiles("Assets/_Project/Scripts", "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(file);
                foreach (Match match in literalRegex.Matches(source))
                {
                    foreach (char c in match.Value)
                    {
                        if (c >= ' ') set.Add(c);
                    }
                }
            }
            for (char c = ' '; c <= '~'; c++) set.Add(c);

            var sorted = new List<char>(set);
            sorted.Sort();
            return new string(sorted.ToArray());
        }

        /// <summary>全部可打印 ASCII（' ' 到 '~'），供等宽数字字体使用。</summary>
        private static string PrintableAscii()
        {
            var chars = new char['~' - ' ' + 1];
            for (int i = 0; i < chars.Length; i++) chars[i] = (char)(' ' + i);
            return new string(chars);
        }

        /// <summary>烘焙单个静态 SDF 字体（临时导入法：复制系统字体→Include Font Data 导入→烘焙→内嵌子资产）；失败抛异常使 batchmode 退出码非 0。</summary>
        private static void BakeFont(string sourceFilePath, string chars, int pointSize, int padding,
            int atlasSize, bool multiAtlas, string path)
        {
            string osFontName = Path.GetFileName(sourceFilePath);
            // ① 复制系统字体文件到工程临时目录（外部路径只读，写入仅在工作区）
            string tempDir = "Assets/_Project/FontsTemp";
            if (!AssetDatabase.IsValidFolder(tempDir)) AssetDatabase.CreateFolder("Assets/_Project", "FontsTemp");
            string tempPath = tempDir + "/" + Path.GetFileName(sourceFilePath);
            File.Copy(sourceFilePath, tempPath, true);
            AssetDatabase.ImportAsset(tempPath);
            // ② 关键：Include Font Data，否则 LoadFontFace 失败
            var importer = (TrueTypeFontImporter)AssetImporter.GetAtPath(tempPath);
            importer.includeFontData = true;
            importer.SaveAndReimport();
            var font = AssetDatabase.LoadAssetAtPath<Font>(tempPath);
            if (font == null) throw new System.Exception("字体导入失败: " + sourceFilePath);
            // ③ 创建静态 SDF 资产
            var fa = TMP_FontAsset.CreateFontAsset(font, pointSize, padding,
                GlyphRenderMode.SDFAA, atlasSize, atlasSize, AtlasPopulationMode.Dynamic, multiAtlas);
            if (fa == null) throw new System.Exception("TMP 字体资产创建失败: " + sourceFilePath);
            fa.TryAddCharacters(chars, out string missing);
            if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("缺字形 " + osFontName + ": " + missing);
            fa.atlasPopulationMode = AtlasPopulationMode.Static; // 烘焙完成转静态，运行时零图集重建
            // ④ 幂等：已存在则先删旧资产再重建；材质图集内嵌子资产
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path) != null) AssetDatabase.DeleteAsset(path);
            fa.material.hideFlags = HideFlags.HideInHierarchy;
            foreach (var tex in fa.atlasTextures) tex.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.CreateAsset(fa, path);
            AssetDatabase.AddObjectToAsset(fa.material, fa);
            foreach (var tex in fa.atlasTextures) AssetDatabase.AddObjectToAsset(tex, fa);
        }
    }
}