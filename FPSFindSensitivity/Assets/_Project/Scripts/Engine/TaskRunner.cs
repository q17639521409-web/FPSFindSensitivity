using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>任务状态机：Idle → Running → Finished。</summary>
    public enum TaskState { Idle, Running, Finished }

    /// <summary>静态靶单局任务驱动：倒计时、命中累计到位时间、结算走 TaskScoring。</summary>
    public class TaskRunner : MonoBehaviour
    {
        [SerializeField] private TaskDefinition _definition;
        [SerializeField] private TargetSpawner _spawner;
        [SerializeField] private Shooting _shooting;
        [SerializeField] private MetricsRecorder _recorder;

        /// <summary>当前任务状态。</summary>
        public TaskState State { get; private set; }

        /// <summary>剩余秒数（仅 Running 时更新）。</summary>
        public float TimeLeft { get; private set; }

        /// <summary>结算数据（Finished 后有效）。</summary>
        public SessionResult Result { get; private set; }

        private float _endTime;
        // 会话内命中用自有计数：到位时间需要逐次累计，Shooting 只给总数
        private int _hits;
        private float _sumTimeToHit;

        private void Start()
        {
            // M1 调试期 Play 即自动开局；后续由 UI 触发 Begin
            Begin();
        }

        /// <summary>开始一局：清零统计、启用射击、摆出靶子并进入倒计时。</summary>
        public void Begin()
        {
            _shooting.ResetStats();
            _shooting.SetEnabled(true);
            _spawner.SpawnAll(_definition);
            if (_recorder != null) _recorder.BeginSession(_spawner.Pool);

            var pool = _spawner.Pool;
            for (int i = 0; i < pool.Length; i++)
            {
                // 先退订再订阅，防止跨局重复订阅
                pool[i].HitReceived -= OnTargetHit;
                pool[i].HitReceived += OnTargetHit;
            }

            _hits = 0;
            _sumTimeToHit = 0f;
            _endTime = Time.time + _definition.sessionDuration;
            TimeLeft = _definition.sessionDuration;
            State = TaskState.Running;
        }

        private void Update()
        {
            if (State != TaskState.Running) return;

            TimeLeft = Mathf.Max(0f, _endTime - Time.time);
            if (_recorder != null) _recorder.SampleFrame(_spawner.Pool, Time.time);
            if (TimeLeft <= 0f)
            {
                Finish();
            }
        }

        private void OnTargetHit(Target t)
        {
            _hits++;
            _sumTimeToHit += Time.time - t.SpawnedAt;
            // 指标须在 Respawn 前结算：重生会改位置，误差序列即失效
            if (_recorder != null) _recorder.RecordHit(t);
            // 命中→换新位同帧完成，无延迟反馈
            _spawner.Respawn(t, _definition);
        }

        private void Finish()
        {
            _shooting.SetEnabled(false);
            _spawner.DespawnAll();

            var pool = _spawner.Pool;
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i].HitReceived -= OnTargetHit;
            }

            // Shots/Hits 结算取 Shooting 全局计数（Begin 已清零）
            Result = new SessionResult
            {
                Shots = _shooting.Shots,
                Hits = _shooting.Hits,
                Accuracy = TaskScoring.Accuracy(_shooting.Shots, _shooting.Hits),
                Score = TaskScoring.Score(_shooting.Shots, _shooting.Hits),
                AvgTimeToHitMs = _hits > 0 ? _sumTimeToHit / _hits * 1000 : 0,
                DurationSeconds = _definition.sessionDuration
            };
            if (_recorder != null)
            {
                _recorder.EndSession();
                var m = _recorder.Session;
                // Result 是 struct：取局部副本改完再赋回
                var r = Result;
                r.OvershootRate = m.OvershootRate;
                r.UndershootRate = m.UndershootRate;
                r.MeanHitOffset = m.MeanHitOffset;
                Result = r;
            }
            State = TaskState.Finished;
        }
    }
}