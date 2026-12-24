using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>一轮训练的顺序段配置（ScriptableObject）。</summary>
    [CreateAssetMenu(fileName = "RoundDefinition", menuName = "FPSFind/Round Definition")]
    public class RoundDefinition : ScriptableObject
    {
        public string roundName = "标准轮";
        public TaskDefinition[] segments;   // 顺序执行
    }
}