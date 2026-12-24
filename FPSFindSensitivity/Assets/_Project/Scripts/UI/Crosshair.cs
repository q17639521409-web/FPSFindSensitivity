using FPSFind.Engine;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>M1 临时 OnGUI 准心 + 命中闪白 + 左上角命中/FPS 统计；M1-05 将替换为 uGUI。</summary>
    public class Crosshair : MonoBehaviour
    {
        private const float FpsWindowSeconds = 0.25f;
        // Idle 静态提示：常量字符串，不随帧重建
        private const string IdleHintText = "按 空格 开始一轮：静态网格 → 极速单靶 → 大范围甩枪";
        [SerializeField] private Color _color = Color.green;
        [SerializeField] private float _armLength = 6f;
        [SerializeField] private float _thickness = 2f;
        [SerializeField] private float _gap = 3f;
        [SerializeField] private float _dotSize = 2f;
        [SerializeField] private float _hitFlashDuration = 0.12f;

        private Shooting _shooting;
        private TaskRunner _runner;
        private float _flashTimer;
        // 缓存上次计数/状态/剩余秒，仅计数变化、FPS 窗口到期、剩余秒整数变化或状态切换时
        // 重建统计字符串，其余帧复用，避免每帧拼接分配
        private int _lastHits = -1;
        private int _lastShots = -1;
        private TaskState _lastState = (TaskState)(-1);
        private int _lastSecondsLeft = -1;
        private string _lastTaskName = string.Empty;
        private string _statsText = string.Empty;
        private int _frameCount;
        private float _fpsTimer;
        private int _fps;
        private bool _fpsWindowExpired;

        private void Start()
        {
            _shooting = FindObjectOfType<Shooting>();
            if (_shooting != null)
            {
                _shooting.HitMarker += OnHitMarker;
            }
            _runner = FindObjectOfType<TaskRunner>();
        }

        private void OnDestroy()
        {
            if (_shooting != null)
            {
                _shooting.HitMarker -= OnHitMarker;
            }
        }

        private void OnHitMarker()
        {
            _flashTimer = _hitFlashDuration;
        }

        private void Update()
        {
            if (_flashTimer > 0f)
            {
                _flashTimer = Mathf.Max(0f, _flashTimer - Time.deltaTime);
            }

            _frameCount++;
            _fpsTimer += Time.deltaTime;
            if (_fpsTimer >= FpsWindowSeconds)
            {
                _fps = Mathf.RoundToInt(_frameCount / _fpsTimer);
                _frameCount = 0;
                _fpsTimer = 0f;
                _fpsWindowExpired = true;
            }
        }

        private void OnGUI()
        {
            // 结算页接管画面：隐藏准心与统计
            if (_runner != null && _runner.State == TaskState.Finished) return;

            if (Event.current.type != EventType.Repaint) return;

            if (_shooting != null)
            {
                int secondsLeft = _runner != null ? Mathf.CeilToInt(_runner.TimeLeft) : 0;
                var state = _runner != null ? _runner.State : TaskState.Idle;
                string taskName = _runner != null ? _runner.CurrentTaskName : string.Empty;
                bool runnerChanged = _runner != null &&
                    (state != _lastState || secondsLeft != _lastSecondsLeft || taskName != _lastTaskName);

                if (_shooting.Hits != _lastHits || _shooting.Shots != _lastShots ||
                    _fpsWindowExpired || runnerChanged)
                {
                    _lastHits = _shooting.Hits;
                    _lastShots = _shooting.Shots;
                    _lastState = state;
                    _lastSecondsLeft = secondsLeft;
                    _lastTaskName = taskName;
                    _fpsWindowExpired = false;

                    if (_runner != null && _runner.State == TaskState.Running)
                    {
                        _statsText = $"[{_runner.CurrentSegmentIndex + 1}/{_runner.SegmentCount} {taskName}] 命中 {_lastHits}/{_lastShots} | FPS {_fps} | 剩余 {secondsLeft}s";
                    }
                    else if (_runner != null && _runner.State == TaskState.Finished)
                    {
                        var r = _runner.Result;
                        _statsText = $"完成 得分{r.Score} 命中率{r.Accuracy:P0} 平均到位{r.AvgTimeToHitMs:F0}ms 过冲{r.OvershootRate:P0} 欠冲{r.UndershootRate:P0} 落点{r.MeanHitOffset:F2} | FPS {_fps}";
                    }
                    else
                    {
                        // Idle / 无 Runner：静态开局提示，常量赋值零分配
                        _statsText = IdleHintText;
                    }
                }
            }

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.color = _flashTimer > 0f ? Color.white : _color;

            // 中心点
            GUI.DrawTexture(
                new Rect(cx - _dotSize * 0.5f, cy - _dotSize * 0.5f, _dotSize, _dotSize),
                Texture2D.whiteTexture);
            // 上臂
            GUI.DrawTexture(
                new Rect(cx - _thickness * 0.5f, cy - _gap - _armLength, _thickness, _armLength),
                Texture2D.whiteTexture);
            // 下臂
            GUI.DrawTexture(
                new Rect(cx - _thickness * 0.5f, cy + _gap, _thickness, _armLength),
                Texture2D.whiteTexture);
            // 左臂
            GUI.DrawTexture(
                new Rect(cx - _gap - _armLength, cy - _thickness * 0.5f, _armLength, _thickness),
                Texture2D.whiteTexture);
            // 右臂
            GUI.DrawTexture(
                new Rect(cx + _gap, cy - _thickness * 0.5f, _armLength, _thickness),
                Texture2D.whiteTexture);

            GUI.color = Color.white;
            GUI.Label(new Rect(10, 10, 300, 24), _statsText);
        }
    }
}