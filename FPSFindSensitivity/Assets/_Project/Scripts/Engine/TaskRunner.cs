using FPSFind.Pure;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FPSFind.Engine
{
    /// <summary>任务状态机：Idle → Running → Finished。</summary>
    public enum TaskState { Idle, Running, Finished }

    /// <summary>静态靶单局任务驱动：倒计时、命中累计到位时间、结算走 TaskScoring。</summary>
    public class TaskRunner : MonoBehaviour
    {
        [SerializeField] private TaskDefinition _definition;
        [SerializeField] private TaskDefinition[] _definitions;   // 可选任务列表（1/2/3 对应下标 0/1/2）
        [SerializeField] private MouseInputService _input;
        [SerializeField] private TargetSpawner _spawner;
        [SerializeField] private Shooting _shooting;
        [SerializeField] private MetricsRecorder _recorder;

        /// <summary>当前任务状态。</summary>
        public TaskState State { get; private set; }

        /// <summary>剩余秒数（仅 Running 时更新）。</summary>
        public float TimeLeft { get; private set; }

        /// <summary>结算数据（Finished 后有效）。</summary>
        public SessionResult Result { get; private set; }

        /// <summary>当前任务名（未选择任务时为空串）。</summary>
        public string CurrentTaskName => _definition != null ? _definition.taskName : string.Empty;

        private float _endTime;
        // 会话内命中用自有计数：到位时间需要逐次累计，Shooting 只给总数
        private int _hits;
        private float _sumTimeToHit;
        private int _expired;

        private void Start()
        {
            // Play 进入待选：解锁光标，等键盘 1/2/3 选任务开局
            _input.SetLocked(false);
        }

        /// <summary>选择任务并开局（下标越界直接 return）。</summary>
        public void SelectAndBegin(int index)
        {
            if (_definitions == null || index < 0 || index >= _definitions.Length) return;
            _definition = _definitions[index];
            Begin();
        }

        /// <summary>以当前任务再来一局（Running 中调用直接 return）。</summary>
        public void Restart()
        {
            if (State == TaskState.Running) return;
            Begin();
        }

        /// <summary>结算后返回待选（仅 Finished 有效）：隐藏靶子、State=Idle、光标保持解锁。</summary>
        public void BackToIdle()
        {
            if (State != TaskState.Finished) return;
            _spawner.DespawnAll();
            State = TaskState.Idle;
        }

        /// <summary>开始一局：清零统计、启用射击、摆出靶子并进入倒计时。</summary>
        public void Begin()
        {
            _input.SetLocked(true);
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
            _expired = 0;
            _endTime = Time.time + _definition.sessionDuration;
            TimeLeft = _definition.sessionDuration;
            State = TaskState.Running;
        }

        private void Update()
        {
            if (State == TaskState.Idle || State == TaskState.Finished)
            {
                // 待选/结算：键盘 1/2/3 事件式选任务（越界由 SelectAndBegin 兜底）
                var keyboard = Keyboard.current;
                if (keyboard == null) return;
                if (keyboard.digit1Key.wasPressedThisFrame) SelectAndBegin(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) SelectAndBegin(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) SelectAndBegin(2);
                return;
            }

            TimeLeft = Mathf.Max(0f, _endTime - Time.time);

            // RapidSingle 过期检查：每帧一次浮点比较，过期重生同帧、零 GC
            if (_definition.mode == TaskMode.RapidSingle)
            {
                var pool = _spawner.Pool;
                if (Time.time - pool[0].SpawnedAt >= _definition.rapidLifetime)
                {
                    _expired++;
                    if (_recorder != null) _recorder.DiscardTarget(pool[0]);
                    _spawner.Respawn(pool[0], _definition);
                }
            }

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
            _input.SetLocked(false);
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
                DurationSeconds = _definition.sessionDuration,
                ExpiredTargets = _expired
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