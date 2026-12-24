using System;
using System.IO;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>本地 JSON 读写服务：容错读取（失败回退默认实例）+ 原子写（tmp 后替换）。只在开局/结算/设置变更时调用，不进 Update 热路径。</summary>
    public static class PersistenceService
    {
        /// <summary>数据根目录：Application.persistentDataPath/FPSFindSensitivity。</summary>
        public static string DirectoryPath => Path.Combine(Application.persistentDataPath, "FPSFindSensitivity");

        /// <summary>settings.json 完整路径。</summary>
        public static string SettingsPath => Path.Combine(DirectoryPath, "settings.json");

        /// <summary>profile.json 完整路径。</summary>
        public static string ProfilePath => Path.Combine(DirectoryPath, "profile.json");

        /// <summary>history.json 完整路径。</summary>
        public static string HistoryPath => Path.Combine(DirectoryPath, "history.json");

        /// <summary>读 JSON；文件缺失/损坏/反序列化失败 → 返回 new T() 并 Debug.LogWarning，绝不抛异常。</summary>
        public static T Load<T>(string path) where T : class, new()
        {
            try
            {
                var result = JsonUtility.FromJson<T>(File.ReadAllText(path));
                if (result != null) return result;
                Debug.LogWarning($"[PersistenceService] 反序列化结果为 null，回退默认值：{path}");
            }
            catch (Exception e)
            {
                // 容错第一：任何读取失败都不能让游戏崩溃，回退默认实例
                Debug.LogWarning($"[PersistenceService] 读取失败，回退默认值：{path}，原因：{e.Message}");
            }
            return new T();
        }

        /// <summary>写 JSON（JsonUtility.ToJson(data, true)）；自动建目录；先写 path+".tmp" 再替换，防半截文件。data/path 非法抛异常。</summary>
        public static void Save<T>(T data, string path) where T : class
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("路径不能为空", nameof(path));

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            var tmpPath = path + ".tmp";
            File.WriteAllText(tmpPath, JsonUtility.ToJson(data, true));
            // 不用 File.Replace：跨平台行为不稳，删除后 Move 更稳妥
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmpPath, path);
        }
    }
}