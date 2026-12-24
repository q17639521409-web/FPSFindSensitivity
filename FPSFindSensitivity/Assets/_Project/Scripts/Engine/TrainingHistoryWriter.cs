using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.Engine
{
    /// <summary>训练轮末自动追加历史：全事件驱动（无 Update），IO 只在轮末一次；查找期间静默跳过，由 FinderController.SaveAndExit 统一写。</summary>
    public class TrainingHistoryWriter : MonoBehaviour
    {
        [SerializeField] private TaskRunner _runner;
        [SerializeField] private FinderController _finder;

        private void Start()
        {
            if (_runner == null)
            {
                Debug.LogError("TrainingHistoryWriter: _runner 未配置，训练历史不会写入");
                return;
            }
            // 先退订再订阅，防重复订阅导致一轮写多条
            _runner.RoundFinished -= OnRoundFinished;
            _runner.RoundFinished += OnRoundFinished;
        }

        private void OnDestroy()
        {
            if (_runner != null)
            {
                _runner.RoundFinished -= OnRoundFinished;
            }
        }

        private void OnRoundFinished()
        {
            // 查找期间的轮次由 FinderController.SaveAndExit 统一写，避免重复
            if (_finder != null && _finder.IsActive) return;

            var app = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);
            // Load 容错回退默认设置，默认值合法，换算不会抛
            double played = GameProfiles.ToCmPer360(app.gameProfile, app.dpi, app.sensitivity);

            var history = PersistenceService.Load<HistoryData>(PersistenceService.HistoryPath);
            HistoryOps.Append(history, new SessionRecord
            {
                id = System.Guid.NewGuid().ToString("N"),
                date = System.DateTime.Now.ToString("o"),
                mode = "training",
                roundName = _runner.CurrentRoundName,
                result = _runner.Result,
                playedCmPer360 = played,
                centerCmPer360 = 0,
                lowCmPer360 = 0,
                highCmPer360 = 0,
                chosenCmPer360 = 0
            });
            PersistenceService.Save(history, PersistenceService.HistoryPath);
        }
    }
}