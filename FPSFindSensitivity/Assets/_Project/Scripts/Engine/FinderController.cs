using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>PSA 查找状态机：Inactive → Testing ⇄ WaitingContinue → Compare → … → Done。</summary>
    public enum FinderState { Inactive, Testing, Compare, Done, WaitingContinue }

    /// <summary>PSA 查找流程编排：全事件驱动（无 Update），公式委托 PsaEngine，IO 走 PersistenceService，仅在 Start/Choose/SaveAndExit 发生。</summary>
    public class FinderController : MonoBehaviour
    {
        [SerializeField] private TaskRunner _runner;
        [SerializeField] private PlayerLook _look;

        private PsaSettings _settings;
        private bool _subscribed;

        // 防误触：进入暂停后 0.3s 内的点击不生效（防止轮末最后一发的点击直接跳过提示）
        private const float MinContinueDelay = 0.3f;
        private float _waitingEnteredAt;

        /// <summary>当前查找状态。</summary>
        public FinderState State { get; private set; }

        /// <summary>查找流程是否进行中。</summary>
        public bool IsActive => State != FinderState.Inactive;

        /// <summary>是否快速模式（3 轮），否则正常模式（7 轮）。</summary>
        public bool IsQuick { get; private set; }

        /// <summary>当前轮下标（0 起）。</summary>
        public int RoundIndex { get; private set; }

        /// <summary>本次查找总轮数。</summary>
        public int RoundCount => _settings.RoundCount;

        /// <summary>false=低档 true=高档；Testing 中表示当前轮，WaitingContinue 中表示即将开始的轮。</summary>
        public bool TestingHighPhase { get; private set; }

        /// <summary>当前轮低档候选 cm/360。</summary>
        public float CurrentLow { get; private set; }

        /// <summary>当前轮高档候选 cm/360。</summary>
        public float CurrentHigh { get; private set; }

        /// <summary>下一轮将应用的 cm/360（WaitingContinue 中用于预告；TestingHighPhase 决定高/低档）。</summary>
        public float NextRoundCmPer360 => TestingHighPhase ? CurrentHigh : CurrentLow;

        /// <summary>当前基线 cm/360（逐轮收敛）。</summary>
        public float BaseCmPer360 { get; private set; }

        /// <summary>本次查找使用的鼠标 DPI。</summary>
        public float Dpi { get; private set; }

        /// <summary>低档轮整轮结算（高档轮开始后有效）。</summary>
        public SessionResult ResultLow { get; private set; }

        /// <summary>高档轮整轮结算（Compare 起有效）。</summary>
        public SessionResult ResultHigh { get; private set; }

        /// <summary>最终推荐区间下限 cm/360（Done 起有效）。</summary>
        public float FinalLow { get; private set; }

        /// <summary>最终推荐区间上限 cm/360（Done 起有效）。</summary>
        public float FinalHigh { get; private set; }

        /// <summary>启动查找：以档案当前灵敏度为基线，立即开跑第 1 轮低档（进行中调用直接 return）。</summary>
        public void Start(bool quick)
        {
            if (IsActive) return;

            var profile = PersistenceService.Load<UserProfile>(PersistenceService.ProfilePath);
            var app = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            Dpi = app.dpi > 0 ? app.dpi : 800;
            // 基线回退链：历史最新 chosenCmPer360 → 档案 currentCmPer360 → 51.95（ARCHITECTURE §4）
            var history = PersistenceService.Load<HistoryData>(PersistenceService.HistoryPath);
            double baseline = HistoryAnalysis.LatestChosenCmPer360(history);
            if (baseline <= 0) baseline = profile.currentCmPer360;
            BaseCmPer360 = baseline > 0 ? (float)baseline : 51.95f;

            IsQuick = quick;
            _settings = quick ? PsaEngine.Quick : PsaEngine.Normal;
            RoundIndex = 0;
            PsaEngine.GetCandidates(BaseCmPer360, _settings, RoundIndex, out var low, out var high);
            CurrentLow = low;
            CurrentHigh = high;

            // 先退订再订阅，防多次查找重复订阅
            _runner.RoundFinished -= OnRoundFinished;
            _runner.RoundFinished += OnRoundFinished;
            _subscribed = true;

            _runner.UiSuppressed = true;
            TestingHighPhase = false;
            State = FinderState.Testing;

            _look.SetSensitivity(Dpi, CurrentLow);
            _runner.Restart();
        }

        /// <summary>用户在 Compare 中选定更好的一档：更新基线并进入下一轮，末轮则产出推荐区间。</summary>
        public void Choose(bool low)
        {
            if (State != FinderState.Compare) return;

            float chosen = low ? CurrentLow : CurrentHigh;
            BaseCmPer360 = PsaEngine.NextBase(BaseCmPer360, chosen);
            RoundIndex++;

            if (RoundIndex >= RoundCount)
            {
                PsaEngine.GetFinalInterval(BaseCmPer360, _settings, out var fl, out var fh);
                FinalLow = fl;
                FinalHigh = fh;
                State = FinderState.Done;
                return;
            }

            PsaEngine.GetCandidates(BaseCmPer360, _settings, RoundIndex, out var nextLow, out var nextHigh);
            CurrentLow = nextLow;
            CurrentHigh = nextHigh;
            TestingHighPhase = false;
            // 暂停等用户点击继续，而不是立即开跑
            _waitingEnteredAt = Time.time;
            State = FinderState.WaitingContinue;
        }

        /// <summary>WaitingContinue 中用户点击继续：应用下一档灵敏度并开跑（0.3s 防误触）。</summary>
        public void ContinueNextRound()
        {
            if (State != FinderState.WaitingContinue) return;
            if (Time.time - _waitingEnteredAt < MinContinueDelay) return;
            _look.SetSensitivity(Dpi, NextRoundCmPer360);
            State = FinderState.Testing;
            _runner.Restart();
        }

        /// <summary>Done 中保存：基线写入档案、追加历史记录，恢复灵敏度并退出查找。</summary>
        public void SaveAndExit()
        {
            if (State != FinderState.Done) return;

            var profile = PersistenceService.Load<UserProfile>(PersistenceService.ProfilePath);
            profile.currentCmPer360 = BaseCmPer360;
            profile.updatedAt = System.DateTime.Now.ToString("o");
            PersistenceService.Save(profile, PersistenceService.ProfilePath);

            var history = PersistenceService.Load<HistoryData>(PersistenceService.HistoryPath);
            HistoryOps.Append(history, new SessionRecord
            {
                id = System.Guid.NewGuid().ToString("N"),
                date = System.DateTime.Now.ToString("o"),
                mode = IsQuick ? "quick" : "normal",
                roundName = "PSA查找",
                centerCmPer360 = BaseCmPer360,
                lowCmPer360 = FinalLow,
                highCmPer360 = FinalHigh,
                chosenCmPer360 = BaseCmPer360,
                playedCmPer360 = BaseCmPer360
            });
            PersistenceService.Save(history, PersistenceService.HistoryPath);

            _look.SetSensitivity(Dpi, BaseCmPer360);
            Cleanup();
            _runner.BackToIdle();
        }

        /// <summary>放弃查找：恢复 UI 并退出（不写盘）。</summary>
        public void Cancel()
        {
            if (!IsActive) return;
            Cleanup();
            _runner.BackToIdle();
        }

        private void OnRoundFinished()
        {
            if (State != FinderState.Testing) return;

            if (!TestingHighPhase)
            {
                ResultLow = _runner.Result;
                TestingHighPhase = true;
                // 暂停等用户点击继续（runner 已解锁光标/隐藏靶子/停射击）
                _waitingEnteredAt = Time.time;
                State = FinderState.WaitingContinue;
            }
            else
            {
                ResultHigh = _runner.Result;
                // runner 已解锁光标，等用户选
                State = FinderState.Compare;
            }
        }

        private void Cleanup()
        {
            _runner.UiSuppressed = false;
            if (_subscribed)
            {
                _runner.RoundFinished -= OnRoundFinished;
                _subscribed = false;
            }
            State = FinderState.Inactive;
        }

        private void OnDestroy()
        {
            if (_subscribed && _runner != null)
            {
                _runner.RoundFinished -= OnRoundFinished;
            }
        }
    }
}