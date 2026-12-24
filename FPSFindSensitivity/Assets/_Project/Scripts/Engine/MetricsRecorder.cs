using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>逐帧采样准星-靶心角度误差并在命中时分析过冲/欠冲/落点。
    /// 缓冲预分配复用（采样/命中路径零 GC），命中分析事件驱动，不轮询。</summary>
    public class MetricsRecorder : MonoBehaviour
    {
        [SerializeField] private Camera _camera;

        private const int Capacity = 2048; // 单靶缓冲容量（300fps 约 6.8s，足够单次甩枪）

        // 分析阈值取 spec 3.3 测试锚点值；后续 spec 需要可调时再暴露配置
        private const float NoiseDeg = 0.3f;
        private const float StallSpeed = 5f;
        private const float ResumeSpeed = 100f;
        private const float MinErrorDeg = 1f;
        private const float MinStallSeconds = 0.05f;

        // 每靶一组连续缓冲（jagged），命中时可整段直传 Pure 分析器，无需拷贝
        private float[][] _times;
        private float[][] _yaw;
        private float[][] _pitch;
        private int[] _counts;
        private Target[] _pool;

        private int _engagements;
        private int _overshootEngagements;
        private int _undershootEngagements;
        private double _hitOffsetSum;

        /// <summary>会话聚合结果（EndSession 后有效）。</summary>
        public SessionMetrics Session { get; private set; }

        /// <summary>开局：绑定池并按需分配缓冲（仅首次/池长变化时分配），全部清零。</summary>
        public void BeginSession(Target[] pool)
        {
            if (pool == null) throw new System.ArgumentNullException(nameof(pool));
            _pool = pool;

            if (_counts == null || _counts.Length != pool.Length)
            {
                _times = new float[pool.Length][];
                _yaw = new float[pool.Length][];
                _pitch = new float[pool.Length][];
                for (int i = 0; i < pool.Length; i++)
                {
                    _times[i] = new float[Capacity];
                    _yaw[i] = new float[Capacity];
                    _pitch[i] = new float[Capacity];
                }
                _counts = new int[pool.Length];
            }
            else
            {
                // 复用旧缓冲：只清零，不重新分配
                for (int i = 0; i < pool.Length; i++)
                {
                    System.Array.Clear(_times[i], 0, Capacity);
                    System.Array.Clear(_yaw[i], 0, Capacity);
                    System.Array.Clear(_pitch[i], 0, Capacity);
                }
                System.Array.Clear(_counts, 0, _counts.Length);
            }

            _engagements = 0;
            _overshootEngagements = 0;
            _undershootEngagements = 0;
            _hitOffsetSum = 0.0;
            Session = default;
        }

        /// <summary>逐帧采样：仅活跃靶追加误差样本；零 GC。</summary>
        public void SampleFrame(Target[] pool, float now)
        {
            if (_counts == null) return;
            for (int i = 0; i < pool.Length; i++)
            {
                var t = pool[i];
                if (!t.gameObject.activeSelf) continue;

                int count = _counts[i];
                // 满则停止追加：单次甩枪远短于容量，截断不影响指标
                if (count >= Capacity) continue;

                ComputeError(t.transform.position - _camera.transform.position,
                    out float yawErr, out float pitchErr);
                _times[i][count] = now;
                _yaw[i][count] = yawErr;
                _pitch[i][count] = pitchErr;
                _counts[i] = count + 1;
            }
        }

        /// <summary>命中结算：两轴各分析一次取和，落点用命中瞬间误差重算；随后清零该靶缓冲。零 GC。</summary>
        public void RecordHit(Target t)
        {
            if (_pool == null || _counts == null) return;

            int slot = -1;
            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i] == t) { slot = i; break; }
            }
            if (slot < 0) return;

            int count = _counts[slot];
            int overshoots = 0;
            int undershoots = 0;
            if (count >= 2)
            {
                // 两轴各算一次取和：简单不漏，主导轴切换也不丢计数
                overshoots = MetricsAnalyzer.CountOvershoots(_yaw[slot], count, NoiseDeg)
                           + MetricsAnalyzer.CountOvershoots(_pitch[slot], count, NoiseDeg);
                undershoots = MetricsAnalyzer.CountUndershoots(_times[slot], _yaw[slot], count,
                                  StallSpeed, ResumeSpeed, MinErrorDeg, MinStallSeconds)
                            + MetricsAnalyzer.CountUndershoots(_times[slot], _pitch[slot], count,
                                  StallSpeed, ResumeSpeed, MinErrorDeg, MinStallSeconds);
            }

            Vector3 dir = t.transform.position - _camera.transform.position;
            ComputeError(dir, out float yawErr, out float pitchErr);
            float radiusDeg = Mathf.Atan2(t.transform.localScale.x * 0.5f, dir.magnitude) * Mathf.Rad2Deg;
            double offset = MetricsAnalyzer.HitOffset(yawErr, pitchErr, radiusDeg);

            _engagements++;
            if (overshoots > 0) _overshootEngagements++;
            if (undershoots > 0) _undershootEngagements++;
            _hitOffsetSum += offset;
            _counts[slot] = 0;
        }

        /// <summary>靶子过期/非命中重生：丢弃该靶缓冲，不计入任何指标。零 GC。</summary>
        public void DiscardTarget(Target t)
        {
            if (_pool == null || _counts == null) return;

            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i] == t)
                {
                    _counts[i] = 0;
                    return;
                }
            }
        }

        /// <summary>会话结束：聚合比率与平均落点（0 局则全 0）。</summary>
        public void EndSession()
        {
            Session = new SessionMetrics
            {
                EngagementCount = _engagements,
                OvershootRate = _engagements > 0 ? (double)_overshootEngagements / _engagements : 0.0,
                UndershootRate = _engagements > 0 ? (double)_undershootEngagements / _engagements : 0.0,
                MeanHitOffset = _engagements > 0 ? _hitOffsetSum / _engagements : 0.0
            };
        }

        // 误差=相机本地系下的 yaw/pitch 角（度）；全 struct 运算，零 GC，禁 new Vector2
        private void ComputeError(Vector3 dir, out float yawErr, out float pitchErr)
        {
            Vector3 local = _camera.transform.InverseTransformDirection(dir);
            yawErr = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            pitchErr = Mathf.Atan2(local.y, Mathf.Sqrt(local.x * local.x + local.z * local.z)) * Mathf.Rad2Deg;
        }
    }
}