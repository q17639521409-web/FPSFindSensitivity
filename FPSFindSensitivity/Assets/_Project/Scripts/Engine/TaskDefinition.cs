using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>静态靶任务配置（ScriptableObject）；移动/生命周期字段由后续 spec 追加。</summary>
    [CreateAssetMenu(fileName = "TaskDefinition", menuName = "FPSFind/Task Definition")]
    public class TaskDefinition : ScriptableObject
    {
        public string taskName = "StaticGrid";
        public int simultaneousTargets = 3;
        public float targetDiameter = 0.5f;
        public float spawnMinX = -6f, spawnMaxX = 6f;
        public float spawnMinY = 0.8f, spawnMaxY = 3.2f;
        public float spawnDistance = 8f;     // 靶子平面 z = -spawnDistance
        public float sessionDuration = 60f;
        public FPSFind.Pure.TaskMode mode = FPSFind.Pure.TaskMode.Grid;
        public float rapidLifetime = 1.5f;   // RapidSingle：靶子存活秒数
        public float flickEdgeJitter = 1f;   // WideFlick：边缘抖动幅度
    }
}