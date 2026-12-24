using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>静态靶对象池：首次 SpawnAll 建池后全程复用，命中重生同帧完成，会话中零 Instantiate/Destroy。</summary>
    public class TargetSpawner : MonoBehaviour
    {
        [SerializeField] private Material _targetMaterial;

        /// <summary>靶子对象池（首次建池后固定不变）。</summary>
        public Target[] Pool { get; private set; }

        /// <summary>首次调用建池（一次性分配允许），之后仅重新摆位并激活，全部复用。</summary>
        public void SpawnAll(TaskDefinition def)
        {
            if (Pool == null)
            {
                Pool = new Target[def.simultaneousTargets];
                for (int i = 0; i < Pool.Length; i++)
                {
                    // 球体自带 SphereCollider，观感各向同性，转视角时 apparent 大小更稳定
                    var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.name = $"PoolTarget_{i}";
                    go.transform.SetParent(transform, false);
                    go.GetComponent<Renderer>().sharedMaterial = _targetMaterial;
                    Pool[i] = go.AddComponent<Target>();
                }
            }

            for (int i = 0; i < Pool.Length; i++)
            {
                PlaceTarget(Pool[i], def);
                Pool[i].gameObject.SetActive(true);
            }
        }

        /// <summary>命中后同帧换新随机位置并刷新 SpawnedAt。</summary>
        public void Respawn(Target t, TaskDefinition def)
        {
            // M1 不做防重叠（接受靶子可能交叠），后续 spec 优化
            PlaceTarget(t, def);
        }

        /// <summary>会话结束隐藏全部靶子，不 Destroy，留待下局复用。</summary>
        public void DespawnAll()
        {
            if (Pool == null) return;
            for (int i = 0; i < Pool.Length; i++)
            {
                Pool[i].gameObject.SetActive(false);
            }
        }

        private static void PlaceTarget(Target t, TaskDefinition def)
        {
            var tr = t.transform;
            tr.position = new Vector3(
                Random.Range(def.spawnMinX, def.spawnMaxX),
                Random.Range(def.spawnMinY, def.spawnMaxY),
                -def.spawnDistance);
            tr.localScale = Vector3.one * def.targetDiameter;
            t.SpawnedAt = Time.time;
        }
    }
}