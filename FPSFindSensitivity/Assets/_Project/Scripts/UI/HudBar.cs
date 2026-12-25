using FPSFind.Engine;
using FPSFind.Pure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>对局 HUD 顶栏（uGUI，M2-01c）：分段刻度/倒计时/得分命中率/FPS/Idle 提示/段间横幅/命中脉冲/告急脉冲；事件驱动，热路径零 GC。</summary>
    public class HudBar : MonoBehaviour
    {
        private const string IdleHintText = "按 空格 开始一轮（4 个项目 · 60 秒）";
        private const float FpsWindowSeconds = 0.25f;
        private const int MaxTicks = 4;
        private const float TickWidth = 20f;
        private const float TickHeight = 10f;
        private const float TickGap = 6f;
        private const float PulseDuration = 0.1f;
        private const float BannerDuration = 1f;
        private const float BannerFadeSeconds = 0.6f;

        private TaskRunner _runner;
        private Shooting _shooting;

        private Canvas _canvas;
        private bool _visible;
        private readonly Image[] _ticks = new Image[MaxTicks];
        private TextMeshProUGUI _taskName;
        private TextMeshProUGUI _countdown;
        private TextMeshProUGUI _stats;
        private RectTransform _statsRect;
        private TextMeshProUGUI _fpsText;
        private TextMeshProUGUI _idleHint;
        private TextMeshProUGUI _bannerText;
        private CanvasGroup _bannerGroup;

        // 门控缓存：仅整秒变化/计数变化/状态切换时重建字符串或切 SetActive，其余帧纯比较
        private TaskState _lastState = (TaskState)(-1);
        private int _lastSecondsLeft = -1;
        private int _lastHits = -1;
        private int _lastShots = -1;
        private bool _urgent;
        private float _pulseTimer;
        private float _bannerTimer;
        private int _frameCount;
        private float _fpsTimer;
        private int _fps;

        private void Awake()
        {
            // 先确保中文/数字字体可用，再一次性构建全部 uGUI 对象（构建期允许分配，热路径零 GC）
            UiTheme.EnsureFont();
            UiTheme.EnsureNumberFont();
            BuildUi();
        }

        private void Start()
        {
            _runner = FindObjectOfType<TaskRunner>();
            _shooting = FindObjectOfType<Shooting>();
            // 先退订再订阅，防止重复订阅
            if (_runner != null)
            {
                _runner.SegmentStarted -= OnSegmentStarted;
                _runner.SegmentStarted += OnSegmentStarted;
            }
            if (_shooting != null)
            {
                _shooting.HitMarker -= OnHitMarker;
                _shooting.HitMarker += OnHitMarker;
            }
        }

        private void OnDestroy()
        {
            if (_runner != null)
            {
                _runner.SegmentStarted -= OnSegmentStarted;
            }
            if (_shooting != null)
            {
                _shooting.HitMarker -= OnHitMarker;
            }
            // 只清理自建 Canvas；无按钮，不建 EventSystem
            if (_canvas != null)
            {
                Destroy(_canvas.gameObject);
            }
        }

        private void Update()
        {
            // FPS：0.25s 窗口计数（Crosshair 原算法），窗口到期才重建字符串
            _frameCount++;
            _fpsTimer += Time.deltaTime;
            if (_fpsTimer >= FpsWindowSeconds)
            {
                _fps = Mathf.RoundToInt(_frameCount / _fpsTimer);
                _frameCount = 0;
                _fpsTimer = 0f;
                _fpsText.text = $"FPS {_fps}";
            }

            // 守卫结果与上帧不同才切 canvas.enabled（查找期间 UiSuppressed 隐藏；Finished 结算页接管）
            bool visible = _runner != null && !_runner.UiSuppressed && _runner.State != TaskState.Finished;
            if (visible != _visible)
            {
                _canvas.enabled = visible;
                _visible = visible;
            }
            if (!visible) return;

            var state = _runner.State;
            if (state != _lastState)
            {
                OnStateChanged(state);
                _lastState = state;
            }

            if (state == TaskState.Running)
            {
                UpdateCountdown();
                UpdateStats();
            }

            // 命中脉冲：100ms 缩放 1.15→1，纯浮点零分配；归零帧复位
            if (_pulseTimer > 0f)
            {
                _pulseTimer = Mathf.Max(0f, _pulseTimer - Time.deltaTime);
                if (_pulseTimer > 0f)
                {
                    float s = 1f + 0.15f * (_pulseTimer / PulseDuration);
                    _statsRect.localScale = new Vector3(s, s, 1f);
                }
                else
                {
                    _statsRect.localScale = Vector3.one;
                }
            }

            // 段间横幅：前 0.4s 全显、后 0.6s 淡出，总 1s；归零帧 alpha 恰为 0，不暂停不全屏
            if (_bannerTimer > 0f)
            {
                _bannerTimer = Mathf.Max(0f, _bannerTimer - Time.deltaTime);
                _bannerGroup.alpha = _bannerTimer > BannerFadeSeconds ? 1f : _bannerTimer / BannerFadeSeconds;
            }
        }

        private void UpdateCountdown()
        {
            // 仅整秒变化帧重建 mm:ss 字符串
            int secondsLeft = Mathf.CeilToInt(_runner.TimeLeft);
            if (secondsLeft != _lastSecondsLeft)
            {
                _lastSecondsLeft = secondsLeft;
                _countdown.text = (secondsLeft / 60).ToString("D2") + ":" + (secondsLeft % 60).ToString("D2");
            }

            if (secondsLeft <= 3)
            {
                // 告急脉冲：PingPong 驱动琥珀↔红，2Hz < 3Hz 光敏安全
                _countdown.color = Color.Lerp(UiTheme.Accent, UiTheme.MissRed, Mathf.PingPong(Time.time * 2f, 1f));
                _urgent = true;
            }
            else if (_urgent)
            {
                // 跨越阈值帧只赋一次，其余帧不碰颜色
                _countdown.color = UiTheme.TextPrimary;
                _urgent = false;
            }
        }

        private void UpdateStats()
        {
            int hits = _shooting != null ? _shooting.Hits : 0;
            int shots = _shooting != null ? _shooting.Shots : 0;
            if (hits == _lastHits && shots == _lastShots) return;

            // 仅命中数增加才算命中帧：段切换清零与首帧缓存复位（-1）不触发脉冲
            bool hitChanged = _lastHits >= 0 && hits > _lastHits;
            _lastHits = hits;
            _lastShots = shots;
            float accuracy = shots > 0 ? (float)hits / shots : 0f;
            _stats.text = $"得分 {TaskScoring.Score(shots, hits)} · 命中 {accuracy:P1}";
            if (hitChanged)
            {
                _pulseTimer = PulseDuration;
            }
        }

        private void OnStateChanged(TaskState state)
        {
            // 状态变化帧一次性切 SetActive 与刷新刻度，平时零操作
            bool running = state == TaskState.Running;
            _countdown.gameObject.SetActive(running);
            _stats.gameObject.SetActive(running);
            _idleHint.gameObject.SetActive(state == TaskState.Idle);
            if (running)
            {
                // 复位门控缓存，保证进入 Running 首帧必重建倒计时与统计
                _lastSecondsLeft = -1;
                _lastHits = -1;
                _lastShots = -1;
                _countdown.color = UiTheme.TextPrimary;
                _urgent = false;
                _pulseTimer = 0f;
                _statsRect.localScale = Vector3.one;
                // Idle→Running 兜底刷新刻度（防订阅时序漏掉首段事件）
                RefreshSegments(_runner.CurrentSegmentIndex);
            }
            else
            {
                // 回 Idle：刻度全部置未到、任务名清空
                RefreshSegments(-1);
            }
        }

        private void OnSegmentStarted(int index)
        {
            // 事件驱动重建横幅文案（非逐帧）；同帧点亮，避免一帧空横幅
            _bannerText.text = $"第 {index + 1} 段 · {_runner.GetSegmentName(index)}";
            _bannerTimer = BannerDuration;
            _bannerGroup.alpha = 1f;
            RefreshSegments(index);
        }

        private void OnHitMarker()
        {
            // 与 Crosshair 闪白同帧触发
            _pulseTimer = PulseDuration;
        }

        private void RefreshSegments(int index)
        {
            // 仅事件回调/状态变化帧调用：<index 已完成暖灰、==index 当前琥珀、>index 未到深灰
            int count = _runner != null ? _runner.SegmentCount : 0;
            for (int i = 0; i < MaxTicks; i++)
            {
                bool active = i < count;
                if (_ticks[i].gameObject.activeSelf != active)
                {
                    _ticks[i].gameObject.SetActive(active);
                }
                if (!active) continue;
                _ticks[i].color = i < index ? UiTheme.TextSecondary : (i == index ? UiTheme.Accent : UiTheme.Border);
            }
            _taskName.text = index >= 0 && _runner != null ? _runner.GetSegmentName(index) : string.Empty;
        }

        private void BuildUi()
        {
            // 首页 10 / 结算 20 之下；全部图形 raycastTarget=false（UiKit 默认），不建 EventSystem
            _canvas = UiKit.CreateCanvas("HudCanvas", 5);
            var root = _canvas.transform;

            // 左上分段区：4 刻度块 + 右侧 12px 接任务名（固定锚点，不用 LayoutGroup）
            var segments = UiKit.CreateRect("Segments", root);
            segments.anchorMin = new Vector2(0f, 1f);
            segments.anchorMax = new Vector2(0f, 1f);
            segments.pivot = new Vector2(0f, 1f);
            segments.anchoredPosition = new Vector2(24f, -20f);
            segments.sizeDelta = new Vector2(340f, 20f);
            for (int i = 0; i < MaxTicks; i++)
            {
                var tick = UiKit.CreateImage("Tick" + i, segments, UiTheme.Border);
                var rect = tick.rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(i * (TickWidth + TickGap), -(20f - TickHeight) * 0.5f);
                rect.sizeDelta = new Vector2(TickWidth, TickHeight);
                _ticks[i] = tick;
            }
            float ticksWidth = MaxTicks * TickWidth + (MaxTicks - 1) * TickGap;
            _taskName = UiKit.CreateText("TaskName", segments, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            _taskName.rectTransform.anchorMin = new Vector2(0f, 1f);
            _taskName.rectTransform.anchorMax = new Vector2(0f, 1f);
            _taskName.rectTransform.pivot = new Vector2(0f, 1f);
            _taskName.rectTransform.anchoredPosition = new Vector2(ticksWidth + 12f, 0f);
            _taskName.rectTransform.sizeDelta = new Vector2(220f, 20f);

            // 顶部中央倒计时：等宽数字 40px
            _countdown = UiKit.CreateNumber("Countdown", root, string.Empty, 40f, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            _countdown.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            _countdown.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _countdown.rectTransform.pivot = new Vector2(0.5f, 1f);
            _countdown.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            _countdown.rectTransform.sizeDelta = new Vector2(200f, 52f);
            _countdown.gameObject.SetActive(false);

            // 右上统计：得分 · 命中率
            _stats = UiKit.CreateText("Stats", root, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineRight);
            _statsRect = _stats.rectTransform;
            _statsRect.anchorMin = new Vector2(1f, 1f);
            _statsRect.anchorMax = new Vector2(1f, 1f);
            _statsRect.pivot = new Vector2(1f, 1f);
            _statsRect.anchoredPosition = new Vector2(-24f, -20f);
            _statsRect.sizeDelta = new Vector2(420f, 32f);
            _stats.gameObject.SetActive(false);

            // 右下 FPS 小字
            _fpsText = UiKit.CreateText("Fps", root, string.Empty, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineRight);
            _fpsText.rectTransform.anchorMin = new Vector2(1f, 0f);
            _fpsText.rectTransform.anchorMax = new Vector2(1f, 0f);
            _fpsText.rectTransform.pivot = new Vector2(1f, 0f);
            _fpsText.rectTransform.anchoredPosition = new Vector2(-24f, 16f);
            _fpsText.rectTransform.sizeDelta = new Vector2(160f, 24f);

            // 底部中央 Idle 开局提示（仅 Idle 显示）
            _idleHint = UiKit.CreateText("IdleHint", root, IdleHintText, UiTheme.FontBody, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            _idleHint.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            _idleHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            _idleHint.rectTransform.pivot = new Vector2(0.5f, 0f);
            _idleHint.rectTransform.anchoredPosition = new Vector2(0f, 24f);
            _idleHint.rectTransform.sizeDelta = new Vector2(800f, 32f);
            _idleHint.gameObject.SetActive(false);

            // 段间横幅：顶部区域不遮准星，CanvasGroup 控淡出
            _bannerText = UiKit.CreateText("SegmentBanner", root, string.Empty, 28f, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            _bannerText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            _bannerText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            _bannerText.rectTransform.pivot = new Vector2(0.5f, 1f);
            _bannerText.rectTransform.anchoredPosition = new Vector2(0f, -80f);
            _bannerText.rectTransform.sizeDelta = new Vector2(600f, 40f);
            _bannerGroup = _bannerText.gameObject.AddComponent<CanvasGroup>();
            _bannerGroup.alpha = 0f;
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
        }
    }
}