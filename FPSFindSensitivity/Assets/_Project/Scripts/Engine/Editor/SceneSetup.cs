using FPSFind.Pure;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FPSFind.Engine.Editor
{
    /// <summary>灰盒测试场景 AimArena 的一键生成（支持 batchmode -executeMethod）。</summary>
    public static class SceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/AimArena.unity";
        private const string MaterialPath = "Assets/_Project/Art/TargetPlaceholder.mat";
        private const string TaskAssetPath = "Assets/_Project/Settings/StaticGrid.asset";
        private const string RapidSingleAssetPath = "Assets/_Project/Settings/RapidSingle.asset";
        private const string WideFlickAssetPath = "Assets/_Project/Settings/WideFlick.asset";
        private const string GridshotAssetPath = "Assets/_Project/Settings/Gridshot.asset";
        private const string RoundAssetPath = "Assets/_Project/Settings/StandardRound.asset";

        [MenuItem("FPSFind/Create Aim Arena Scene")]
        public static void CreateAimArena()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 封闭房间：内空间 x∈[-8,8]、z∈[-8,4]、高 5，正面墙 Wall_North 内表面 z=-8
            CreateCube("Ground", new Vector3(0f, -0.05f, -2f), new Vector3(16.5f, 0.1f, 13f));
            CreateCube("Ceiling", new Vector3(0f, 5.05f, -2f), new Vector3(16.5f, 0.1f, 13f));
            CreateCube("Wall_North", new Vector3(0f, 2.5f, -8.25f), new Vector3(16.5f, 5f, 0.5f));
            CreateCube("Wall_South", new Vector3(0f, 2.5f, 4.25f), new Vector3(16.5f, 5f, 0.5f));
            CreateCube("Wall_West", new Vector3(-8.25f, 2.5f, -2f), new Vector3(0.5f, 5f, 13f));
            CreateCube("Wall_East", new Vector3(8.25f, 2.5f, -2f), new Vector3(0.5f, 5f, 13f));

            var lightGo = new GameObject("Directional Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var cameraGo = new GameObject("PlayerCamera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 1.7f, 0f);
            var camera = cameraGo.AddComponent<Camera>();
            // 106° 水平 FOV @16:9 的等效垂直初始值，运行时由 PlayerLook 按实际宽高比换算
            camera.fieldOfView = 73.74f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 200f;
            cameraGo.AddComponent<AudioListener>();
            var input = cameraGo.AddComponent<MouseInputService>();
            var look = cameraGo.AddComponent<PlayerLook>();
            var shooting = cameraGo.AddComponent<Shooting>();
            cameraGo.AddComponent<PerformanceSettings>();

            var hudGo = new GameObject("HUD");
            hudGo.AddComponent<FPSFind.UI.Crosshair>();
            hudGo.AddComponent<FPSFind.UI.ResultsPage>();
            hudGo.AddComponent<FPSFind.UI.FinderPage>();
            hudGo.AddComponent<FPSFind.UI.HomePage>();
            hudGo.AddComponent<FPSFind.UI.SettingsPage>();
            hudGo.AddComponent<FPSFind.UI.HistoryPage>();
            hudGo.AddComponent<FPSFind.UI.HudBar>();

            // 占位靶材质存为资产，保证场景保存后引用不丢失
            var targetMaterial = GetOrCreateTargetMaterial();

            // 靶子不再手摆：由 TargetSpawner 运行时按配置建池生成
            var definition = GetOrCreateTaskDefinition();
            var rapidSingle = GetOrCreateRapidSingleDefinition();
            var wideFlick = GetOrCreateWideFlickDefinition();
            var gridshot = GetOrCreateGridshotDefinition();

            // M1-07b spec 明确授权：四任务时长统一 15s（一轮 60s），新旧资产都显式改写
            // M1-07c：靶贴正面墙（内表面 z=-8），球心离墙"半径+0.05 间隙"
            definition.sessionDuration = 15f;
            definition.spawnDistance = 7.7f;
            EditorUtility.SetDirty(definition);
            rapidSingle.sessionDuration = 15f;
            rapidSingle.spawnDistance = 7.7f;
            EditorUtility.SetDirty(rapidSingle);
            wideFlick.sessionDuration = 15f;
            wideFlick.spawnDistance = 7.7f;
            EditorUtility.SetDirty(wideFlick);
            gridshot.sessionDuration = 15f;
            gridshot.spawnDistance = 7.55f;
            EditorUtility.SetDirty(gridshot);

            var round = GetOrCreateStandardRound(definition, rapidSingle, wideFlick, gridshot);
            var taskGo = new GameObject("TaskManager");
            var spawner = taskGo.AddComponent<TargetSpawner>();
            var spawnerSo = new SerializedObject(spawner);
            spawnerSo.FindProperty("_targetMaterial").objectReferenceValue = targetMaterial;
            spawnerSo.FindProperty("_poolCapacity").intValue = 6;
            spawnerSo.ApplyModifiedPropertiesWithoutUndo();

            var recorder = taskGo.AddComponent<MetricsRecorder>();
            var recorderSo = new SerializedObject(recorder);
            recorderSo.FindProperty("_camera").objectReferenceValue = camera;
            recorderSo.ApplyModifiedPropertiesWithoutUndo();

            var runner = taskGo.AddComponent<TaskRunner>();
            var runnerSo = new SerializedObject(runner);
            runnerSo.FindProperty("_round").objectReferenceValue = round;
            runnerSo.FindProperty("_input").objectReferenceValue = input;
            runnerSo.FindProperty("_spawner").objectReferenceValue = spawner;
            runnerSo.FindProperty("_shooting").objectReferenceValue = shooting;
            runnerSo.FindProperty("_recorder").objectReferenceValue = recorder;
            runnerSo.FindProperty("_look").objectReferenceValue = look;
            runnerSo.ApplyModifiedPropertiesWithoutUndo();

            var finder = taskGo.AddComponent<FinderController>();
            var finderSo = new SerializedObject(finder);
            finderSo.FindProperty("_runner").objectReferenceValue = runner;
            finderSo.FindProperty("_look").objectReferenceValue = look;
            finderSo.ApplyModifiedPropertiesWithoutUndo();

            var historyWriter = taskGo.AddComponent<TrainingHistoryWriter>();
            var hwSo = new SerializedObject(historyWriter);
            hwSo.FindProperty("_runner").objectReferenceValue = runner;
            hwSo.FindProperty("_finder").objectReferenceValue = finder;
            hwSo.ApplyModifiedPropertiesWithoutUndo();

            EnsureFolder("Assets/_Project", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"AimArena 场景已生成：{ScenePath}");
        }

        private static GameObject CreateCube(string name, Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = position;
            go.transform.localScale = scale;
            // 天花板等房间 cube 不关阴影会挡住平行光，房间全黑；接收阴影保持默认
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private static TaskDefinition GetOrCreateTaskDefinition()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TaskDefinition>(TaskAssetPath);
            if (existing != null) return existing;

            EnsureFolder("Assets/_Project", "Settings");
            var definition = ScriptableObject.CreateInstance<TaskDefinition>();
            AssetDatabase.CreateAsset(definition, TaskAssetPath);
            return definition;
        }

        private static TaskDefinition GetOrCreateRapidSingleDefinition()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TaskDefinition>(RapidSingleAssetPath);
            if (existing != null) return existing;

            EnsureFolder("Assets/_Project", "Settings");
            var definition = ScriptableObject.CreateInstance<TaskDefinition>();
            definition.taskName = "极速单靶";
            definition.mode = TaskMode.RapidSingle;
            definition.simultaneousTargets = 1;
            definition.rapidLifetime = 1.5f;
            AssetDatabase.CreateAsset(definition, RapidSingleAssetPath);
            return definition;
        }

        private static TaskDefinition GetOrCreateWideFlickDefinition()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TaskDefinition>(WideFlickAssetPath);
            if (existing != null) return existing;

            EnsureFolder("Assets/_Project", "Settings");
            var definition = ScriptableObject.CreateInstance<TaskDefinition>();
            definition.taskName = "大范围甩枪";
            definition.mode = TaskMode.WideFlick;
            definition.simultaneousTargets = 1;
            definition.flickEdgeJitter = 1f;
            AssetDatabase.CreateAsset(definition, WideFlickAssetPath);
            return definition;
        }

        private static TaskDefinition GetOrCreateGridshotDefinition()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TaskDefinition>(GridshotAssetPath);
            if (existing != null) return existing;

            EnsureFolder("Assets/_Project", "Settings");
            var definition = ScriptableObject.CreateInstance<TaskDefinition>();
            definition.taskName = "多目标速点";
            definition.mode = TaskMode.Grid;
            definition.simultaneousTargets = 6;
            // 与其他项目统一 0.5（2026-12-25 用户反馈：不要大球）
            definition.targetDiameter = 0.5f;
            definition.sessionDuration = 15f;
            AssetDatabase.CreateAsset(definition, GridshotAssetPath);
            return definition;
        }

        private static RoundDefinition GetOrCreateStandardRound(TaskDefinition staticGrid, TaskDefinition rapidSingle, TaskDefinition wideFlick, TaskDefinition gridshot)
        {
            var existing = AssetDatabase.LoadAssetAtPath<RoundDefinition>(RoundAssetPath);
            var round = existing != null ? existing : ScriptableObject.CreateInstance<RoundDefinition>();
            round.roundName = "标准轮";
            // 既有资产只有 3 段，新旧都显式覆盖，保证 Gridshot 进轮
            round.segments = new[] { staticGrid, rapidSingle, wideFlick, gridshot };
            EditorUtility.SetDirty(round);
            if (existing == null)
            {
                EnsureFolder("Assets/_Project", "Settings");
                AssetDatabase.CreateAsset(round, RoundAssetPath);
            }
            return round;
        }

        private static Material GetOrCreateTargetMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (existing != null) return existing;

            EnsureFolder("Assets/_Project", "Art");
            var material = new Material(Shader.Find("Standard"));
            ColorUtility.TryParseHtmlString("#FF4444", out var red);
            material.color = red;
            AssetDatabase.CreateAsset(material, MaterialPath);
            return material;
        }

        private static void EnsureFolder(string parent, string name)
        {
            var path = parent + "/" + name;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}