using FPSFind.Pure;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FPSFind.Engine
{
    /// <summary>任务状态机：Idle → Running → Finished。</summary>
    public enum TaskState { Idle, Running, Finished }

    /// <summary>轮次状态机：空格开局后按 RoundDefinition 顺序自动串完各段，轮末加权聚合出整轮结算。</summary>
    public class TaskRunner : MonoBehaviour
    {
        private const int MaxSegments = 8;

        [SerializeField] private RoundDefinition _round;
        [SerializeField] private MouseInputService _input;
        [SerializeField] private TargetSpawner _spawner;
        [SerializeField] private Shooting _shooting;
        [SerializeField] private MetricsRecorder _recorder;
        [SerializeField] private PlayerLook _look;

        // 分段结算缓冲预分配、跨轮复用：段间/轮间切换零 GC
        private readonly SessionResult[] _segmentResults = new SessionResult[MaxSegments];

        /// <summary>当前任务状态。</summary>
        public TaskState State { get; private set; }

        /// <summary>当前段剩余秒数（仅 Running 时更新）。</summary>
        public float TimeLeft { get; private set; }

        /// <summary>整轮聚合结算（Finished 后有效）。</summary>
        public SessionResult Result { get; private set; }

        /// <summary>整轮结束事件（State 置为 Finished 之后触发；订阅者可能同帧 Restart，触发点必须是 EndSegment 的最后一条语句）。</summary>
        public event System.Action RoundFinished;

        /// <summary>段开始事件（BeginSegment 末尾、State=Running 之后触发；参数为段下标 0 起）。订阅者不得在其中 Restart。</summary>
        public event System.Action<int> SegmentStarted;

        /// <summary>为 true 时训练结算页/首页隐藏（PSA 查找期间由 FinderController 置位）。</summary>
        public bool UiSuppressed { get; set; }

        /// <summary>本轮段数。</summary>
        public int SegmentCount => _segCount;

        /// <summary>当前段下标（Finished 后等于段数）。</summary>
        public int CurrentSegmentIndex => _segIndex;

        /// <summary>当前段任务名（无有效段时为空串）。</summary>
        public string CurrentTaskName => _round != null && _round.segments != null && _segIndex < _round.segments.Length && _round.segments[_segIndex] != null ? _round.segments[_segIndex].taskName : string.Empty;

        /// <summary>当前轮名（结算页标题用）。</summary>
        public string CurrentRoundName => _round != null ? _round.roundName : string.Empty;

        private int _segIndex;
        private int _segCount;
        private TaskDefinition CurrentDef => _round.segments[_segIndex];

        private float _endTime;
        // 会话内命中用自有计数：到位时间需要逐次累计，Shooting 只给总数
        private int _hits;
        private float _sumTimeToHit;
        private int _expired;

        private void Start()
        {
            // Play 进入待机：解锁光标，等空格开局
            _input.SetLocked(false);
            State = TaskState.Idle;
        }

        /// <summary>取第 i 段任务名（越界返回空串）。</summary>
        public string GetSegmentName(int i)
        {
            if (_round == null || _round.segments == null ||
                i < 0 || i >= _segCount || i >= _round.segments.Length ||
                _round.segments[i] == null)
            {
                return string.Empty;
            }
            return _round.segments[i].taskName;
        }

        /// <summary>取第 i 段结算（越界返回 default）。</summary>
        public SessionResult GetSegmentResult(int i)
        {
            if (i < 0 || i >= _segCount) return default;
            return _segmentResults[i];
        }

        /// <summary>重开整轮（Running 中调用直接 return）。</summary>
        public void Restart()
        {
            if (State == TaskState.Running) return;
            BeginRound();
        }

        /// <summary>结算后返回待机（仅 Finished 有效）：隐藏靶子、State=Idle、光标保持解锁。</summary>
        public void BackToIdle()
        {
            if (State != TaskState.Finished) return;
            _spawner.DespawnAll();
            State = TaskState.Idle;
        }

        private void Update()
        {
            if (State == TaskState.Idle)
            {
                // 空格事件式开局；Finished 不响应键盘（由结算页按钮驱动）
                var keyboard = Keyboard.current;
                if (keyboard == null) return;
                if (keyboard.spaceKey.wasPressedThisFrame) BeginRound();
                return;
            }
            if (State == TaskState.Finished) return;

            TimeLeft = Mathf.Max(0f, _endTime - Time.time);

            // RapidSingle 过期检查：每帧一次浮点比较，过期重生同帧、零 GC
            if (CurrentDef.mode == TaskMode.RapidSingle)
            {
                var pool = _spawner.Pool;
                if (Time.time - pool[0].SpawnedAt >= CurrentDef.rapidLifetime)
                {
                    _expired++;
                    if (_recorder != null) _recorder.DiscardTarget(pool[0]);
                    _spawner.Respawn(pool[0], CurrentDef);
                }
            }

            if (_recorder != null) _recorder.SampleFrame(_spawner.Pool, Time.time);
            if (TimeLeft <= 0f)
            {
                EndSegment();
            }
        }

        private void BeginRound()
        {
            if (_round == null || _round.segments == null || _round.segments.Length == 0)
            {
                Debug.LogError("TaskRunner: RoundDefinition 未配置或 segments 为空，无法开局");
                return;
            }
            // 每轮从同一中性视角开始（用户反馈：每轮重新开始）
            if (_look != null) _look.ResetView();
            _segCount = Mathf.Min(_round.segments.Length, MaxSegments);
            _segIndex = 0;
            BeginSegment();
        }

        private void BeginSegment()
        {
            _input.SetLocked(true);
            _shooting.ResetStats();
            _shooting.SetEnabled(true);
            _spawner.SpawnAll(CurrentDef);
            if (_recorder != null) _recorder.BeginSession(_spawner.Pool);

            var pool = _spawner.Pool;
            for (int i = 0; i < pool.Length; i++)
            {
                // 先退订再订阅，防止跨段重复订阅
                pool[i].HitReceived -= OnTargetHit;
                pool[i].HitReceived += OnTargetHit;
            }

            _hits = 0;
            _sumTimeToHit = 0f;
            _expired = 0;
            _endTime = Time.time + CurrentDef.sessionDuration;
            TimeLeft = CurrentDef.sessionDuration;
            State = TaskState.Running;
            SegmentStarted?.Invoke(_segIndex);
        }

        private void OnTargetHit(Target t)
        {
            _hits++;
            _sumTimeToHit += Time.time - t.SpawnedAt;
            // 指标须在 Respawn 前结算：重生会改位置，误差序列即失效
            if (_recorder != null) _recorder.RecordHit(t);
            // 命中→换新位同帧完成，无延迟反馈
            _spawner.Respawn(t, CurrentDef);
        }

        private void EndSegment()
        {
            // Shots/Hits 结算取 Shooting 全局计数（BeginSegment 已清零）；struct 局部值零 GC
            var r = new SessionResult
            {
                Shots = _shooting.Shots,
                Hits = _shooting.Hits,
                Accuracy = TaskScoring.Accuracy(_shooting.Shots, _shooting.Hits),
                Score = TaskScoring.Score(_shooting.Shots, _shooting.Hits),
                AvgTimeToHitMs = _hits > 0 ? _sumTimeToHit / _hits * 1000 : 0,
                DurationSeconds = CurrentDef.sessionDuration,
                ExpiredTargets = _expired
            };
            if (_recorder != null)
            {
                // 先 EndSession 再取 Session，EngagementCount 才是本段终值
                _recorder.EndSession();
                var m = _recorder.Session;
                r.OvershootRate = m.OvershootRate;
                r.UndershootRate = m.UndershootRate;
                r.MeanHitOffset = m.MeanHitOffset;
                r.EngagementCount = m.EngagementCount;
            }
            _segmentResults[_segIndex] = r;

            var pool = _spawner.Pool;
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i].HitReceived -= OnTargetHit;
            }

            _segIndex++;
            if (_segIndex < _segCount)
            {
                // 同帧切下一段：光标保持锁定，不闪屏不暂停
                BeginSegment();
                return;
            }

            // 整轮结束：聚合只在轮末算一次
            _input.SetLocked(false);
            _shooting.SetEnabled(false);
            _spawner.DespawnAll();
            Result = RoundAggregator.Aggregate(_segmentResults, _segCount);
            State = TaskState.Finished;
            RoundFinished?.Invoke();
        }
    }
}