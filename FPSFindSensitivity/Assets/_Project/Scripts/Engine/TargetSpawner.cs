using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>静态靶对象池：首次 SpawnAll 建池后全程复用，命中重生同帧完成，会话中零 Instantiate/Destroy。</summary>
    public class TargetSpawner : MonoBehaviour
    {
        private const int MaxAttempts = 32;

        [SerializeField] private Material _targetMaterial;

        // rng 与占位缓冲建池时分配一次后复用，重生路径零 GC
        private readonly System.Random _rng = new System.Random();
        private float[] _occX;
        private float[] _occY;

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
                _occX = new float[Pool.Length];
                _occY = new float[Pool.Length];
            }

            // 先全隐藏再逐个摆位激活：采样时占位集只含已摆好的靶子，避免新物体默认在原点造成假占位
            for (int i = 0; i < Pool.Length; i++)
            {
                Pool[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < Pool.Length; i++)
            {
                PlaceWithSampling(Pool[i], def);
                Pool[i].gameObject.SetActive(true);
            }
        }

        /// <summary>命中后同帧换新随机位置并刷新 SpawnedAt；采样排除自身，与其余活跃靶保持最小球心距。</summary>
        public void Respawn(Target t, TaskDefinition def)
        {
            PlaceWithSampling(t, def);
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

        private void PlaceWithSampling(Target t, TaskDefinition def)
        {
            int n = 0;
            for (int i = 0; i < Pool.Length; i++)
            {
                var p = Pool[i];
                if (p != t && p.gameObject.activeSelf)
                {
                    var pos = p.transform.position;
                    _occX[n] = pos.x;
                    _occY[n] = pos.y;
                    n++;
                }
            }

            // 32 次尝试全失败概率极低；失败时接受最后候选兜底，保证重生同帧完成、不阻塞
            SpawnSampler.TrySample(def.spawnMinX, def.spawnMaxX, def.spawnMinY, def.spawnMaxY,
                def.targetDiameter * 1.5f, _occX, _occY, n, MaxAttempts, _rng, out float x, out float y);

            var tr = t.transform;
            tr.position = new Vector3(x, y, -def.spawnDistance);
            tr.localScale = Vector3.one * def.targetDiameter;
            t.SpawnedAt = Time.time;
        }
    }
}