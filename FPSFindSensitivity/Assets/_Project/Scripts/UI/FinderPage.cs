using FPSFind.Engine;
using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>PSA 查找页（M1 临时 OnGUI）：Testing 顶部横幅 / Compare 左右成绩对比 / Done 推荐区间与游戏换算 / WaitingContinue 全屏切换暂停面板（预告下一轮灵敏度，点击鼠标继续）。</summary>
    public class FinderPage : MonoBehaviour
    {
        // 深色半透明底与 ResultsPage 一致：静态只读，避免逐帧构造
        private static readonly Color BackgroundColor = new Color(0.04f, 0.05f, 0.08f, 0.92f);

        private const float BannerWidth = 620f;
        private const float BannerHeight = 44f;
        private const float BannerY = 12f;

        private const float ContentWidth = 704f; // 340*2 + 24
        private const float TitleHeight = 48f;
        private const float PanelWidth = 340f;
        private const float PanelHeight = 280f;
        private const float PanelGap = 24f;
        private const float HintHeight = 40f;
        private const float RangePanelHeight = 120f;
        private const float GamesPanelHeight = 90f;
        private const float ButtonWidth = 200f;
        private const float ButtonHeight = 44f;
        private const float Gap = 16f;

        private const string HintText = "凭手感为主，数据为辅：哪一档打得更舒服？";

        private const float WaitingContentWidth = 620f;
        private const float WaitingTitleHeight = 64f;
        private const float WaitingNextHeight = 110f;
        private const float WaitingHintHeight = 48f;
        private const float WaitingGap = 16f;
        private const float WaitingCancelGap = 24f;
        private const float CancelButtonWidth = 200f;
        private const float CancelButtonHeight = 40f;
        private const int MetricLineCount = 5;
        private const float PanelHeaderHeight = 48f;
        private const float PanelLineHeight = 44f;

        private FinderController _finder;

        // 文案缓存键：(State, RoundIndex, TestingHighPhase) 任一变化才重建，其余帧零拼接零分配
        private bool _built;
        private FinderState _lastState;
        private int _lastRoundIndex;
        private bool _lastHighPhase;

        private string _bannerText = string.Empty;
        private string _titleText = string.Empty;
        private string _lowHeaderText = string.Empty;
        private string _highHeaderText = string.Empty;
        private string _rangeText = string.Empty;
        private string _centerText = string.Empty;
        private string _gamesText = string.Empty;
        private string _waitingNextText = string.Empty;
        // 指标行数组预分配复用，重建只替换元素
        private readonly string[] _lowLines = new string[MetricLineCount];
        private readonly string[] _highLines = new string[MetricLineCount];

        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _bigStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _hintStyle;

        private void Start()
        {
            _finder = FindObjectOfType<FinderController>();
        }

        private void OnGUI()
        {
            if (_finder == null || !_finder.IsActive)
            {
                _built = false;
                return;
            }

            var state = _finder.State;
            if (!_built || state != _lastState ||
                _finder.RoundIndex != _lastRoundIndex ||
                _finder.TestingHighPhase != _lastHighPhase)
            {
                RebuildText(state);
                _lastState = state;
                _lastRoundIndex = _finder.RoundIndex;
                _lastHighPhase = _finder.TestingHighPhase;
                _built = true;
            }

            EnsureStyles();

            switch (state)
            {
                case FinderState.Testing:
                    DrawTesting();
                    break;
                case FinderState.Compare:
                    DrawCompare();
                    break;
                case FinderState.Done:
                    DrawDone();
                    break;
                case FinderState.WaitingContinue:
                    DrawWaiting();
                    break;
            }
        }

        private void RebuildText(FinderState state)
        {
            switch (state)
            {
                case FinderState.Testing:
                    _bannerText = $"灵敏度查找 · 第{_finder.RoundIndex + 1}/{_finder.RoundCount}轮 · 正在测试{(_finder.TestingHighPhase ? "高档" : "低档")} {(_finder.TestingHighPhase ? _finder.CurrentHigh : _finder.CurrentLow):F1} cm/360";
                    break;
                case FinderState.Compare:
                    _titleText = $"第 {_finder.RoundIndex + 1}/{_finder.RoundCount} 轮对比 · 选更好的一档";
                    _lowHeaderText = $"低档 {_finder.CurrentLow:F1} cm/360";
                    _highHeaderText = $"高档 {_finder.CurrentHigh:F1} cm/360";
                    FillMetricLines(_lowLines, _finder.ResultLow);
                    FillMetricLines(_highLines, _finder.ResultHigh);
                    break;
                case FinderState.Done:
                    _titleText = "查找完成";
                    _rangeText = $"{_finder.FinalLow:F1} ~ {_finder.FinalHigh:F1} cm/360";
                    _centerText = $"中心 {_finder.BaseCmPer360:F1} cm/360 · 在区间内按手感微调";
                    _gamesText = $"CS2 ≈ {GameProfiles.ToGameSensitivity("cs2", _finder.Dpi, _finder.BaseCmPer360):F3}    Valorant ≈ {GameProfiles.ToGameSensitivity("valorant", _finder.Dpi, _finder.BaseCmPer360):F3}";
                    break;
                case FinderState.WaitingContinue:
                    _titleText = FinderPrompts.WaitingTitle(_finder.RoundIndex, _finder.RoundCount, _finder.TestingHighPhase);
                    _waitingNextText = FinderPrompts.NextRoundLine(_finder.NextRoundCmPer360, _finder.TestingHighPhase);
                    break;
            }
        }

        private static void FillMetricLines(string[] lines, SessionResult r)
        {
            lines[0] = $"得分 {r.Score:F0}";
            lines[1] = $"命中率 {r.Accuracy:P0}";
            lines[2] = $"平均到位 {r.AvgTimeToHitMs:F0} ms";
            lines[3] = $"过冲 {r.OvershootRate:P0}";
            lines[4] = $"欠冲 {r.UndershootRate:P0}";
        }

        private void DrawTesting()
        {
            // 只画顶部横幅，不画全屏背景（准心/统计照常可见），无按钮
            if (Event.current.type != EventType.Repaint) return;

            var rect = new Rect((Screen.width - BannerWidth) * 0.5f, BannerY, BannerWidth, BannerHeight);
            GUI.Box(rect, string.Empty);
            GUI.Label(rect, _bannerText, _hintStyle);
        }

        private void DrawCompare()
        {
            // 固定 Rect 布局（不用 GUILayout）：各 EventType 坐标一致，按钮点击不漂移
            float contentHeight = TitleHeight + Gap + PanelHeight + Gap + HintHeight + Gap + ButtonHeight;
            float x = (Screen.width - ContentWidth) * 0.5f;
            float y = Mathf.Max(Gap, (Screen.height - contentHeight) * 0.5f);

            var titleRect = new Rect(x, y, ContentWidth, TitleHeight);
            y += TitleHeight + Gap;
            var lowRect = new Rect(x, y, PanelWidth, PanelHeight);
            var highRect = new Rect(x + PanelWidth + PanelGap, y, PanelWidth, PanelHeight);
            y += PanelHeight + Gap;
            var hintRect = new Rect(x, y, ContentWidth, HintHeight);
            y += HintHeight + Gap;

            float buttonsX = (Screen.width - (ButtonWidth * 2f + PanelGap)) * 0.5f;
            var lowButtonRect = new Rect(buttonsX, y, ButtonWidth, ButtonHeight);
            var highButtonRect = new Rect(buttonsX + ButtonWidth + PanelGap, y, ButtonWidth, ButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                DrawBackground();
                GUI.Box(titleRect, string.Empty);
                GUI.Label(titleRect, _titleText, _titleStyle);
                DrawMetricPanel(lowRect, _lowHeaderText, _lowLines);
                DrawMetricPanel(highRect, _highHeaderText, _highLines);
                GUI.Box(hintRect, string.Empty);
                GUI.Label(hintRect, HintText, _hintStyle);
            }

            // 按钮在所有 EventType 都执行，保证 MouseDown/Up 正常成对
            if (GUI.Button(lowButtonRect, "低档更好"))
            {
                _finder.Choose(true);
            }
            if (GUI.Button(highButtonRect, "高档更好"))
            {
                _finder.Choose(false);
            }
        }

        private void DrawDone()
        {
            float contentHeight = TitleHeight + Gap + RangePanelHeight + Gap + GamesPanelHeight + Gap + ButtonHeight;
            float x = (Screen.width - ContentWidth) * 0.5f;
            float y = Mathf.Max(Gap, (Screen.height - contentHeight) * 0.5f);

            var titleRect = new Rect(x, y, ContentWidth, TitleHeight);
            y += TitleHeight + Gap;
            var rangeRect = new Rect(x, y, ContentWidth, RangePanelHeight);
            y += RangePanelHeight + Gap;
            var gamesRect = new Rect(x, y, ContentWidth, GamesPanelHeight);
            y += GamesPanelHeight + Gap;

            float buttonsX = (Screen.width - (ButtonWidth * 2f + PanelGap)) * 0.5f;
            var saveRect = new Rect(buttonsX, y, ButtonWidth, ButtonHeight);
            var cancelRect = new Rect(buttonsX + ButtonWidth + PanelGap, y, ButtonWidth, ButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                DrawBackground();
                GUI.Box(titleRect, string.Empty);
                GUI.Label(titleRect, _titleText, _titleStyle);

                GUI.Box(rangeRect, string.Empty);
                GUI.Label(new Rect(rangeRect.x, rangeRect.y + 12f, rangeRect.width, 56f), _rangeText, _bigStyle);
                GUI.Label(new Rect(rangeRect.x, rangeRect.y + 72f, rangeRect.width, 36f), _centerText, _smallStyle);

                GUI.Box(gamesRect, string.Empty);
                GUI.Label(gamesRect, _gamesText, _hintStyle);
            }

            if (GUI.Button(saveRect, "保存为我的灵敏度"))
            {
                _finder.SaveAndExit();
            }
            if (GUI.Button(cancelRect, "放弃结果"))
            {
                _finder.Cancel();
            }
        }

        private void DrawWaiting()
        {
            float totalHeight = WaitingTitleHeight + WaitingGap + WaitingNextHeight + WaitingGap + WaitingHintHeight + WaitingCancelGap + CancelButtonHeight;
            float x = (Screen.width - WaitingContentWidth) * 0.5f;
            float y = Mathf.Max(WaitingGap, (Screen.height - totalHeight) * 0.5f);

            var titleRect = new Rect(x, y, WaitingContentWidth, WaitingTitleHeight);
            y += WaitingTitleHeight + WaitingGap;
            var nextRect = new Rect(x, y, WaitingContentWidth, WaitingNextHeight);
            y += WaitingNextHeight + WaitingGap;
            var hintRect = new Rect(x, y, WaitingContentWidth, WaitingHintHeight);
            y += WaitingHintHeight + WaitingCancelGap;
            var cancelRect = new Rect((Screen.width - CancelButtonWidth) * 0.5f, y, CancelButtonWidth, CancelButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                DrawBackground();
                GUI.Box(titleRect, string.Empty);
                GUI.Label(titleRect, _titleText, _titleStyle);
                GUI.Box(nextRect, string.Empty);
                GUI.Label(nextRect, _waitingNextText, _bigStyle);
                GUI.Box(hintRect, string.Empty);
                GUI.Label(hintRect, FinderPrompts.ContinueHint, _hintStyle);
            }

            // 取消按钮在所有 EventType 执行，保证 MouseDown/Up 成对
            if (GUI.Button(cancelRect, "放弃查找"))
            {
                _finder.Cancel();
                return;
            }

            // 点击任意处继续（左键；取消按钮区域除外；0.3s 防误触由 Engine 守卫）
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                !cancelRect.Contains(Event.current.mousePosition))
            {
                _finder.ContinueNextRound();
                Event.current.Use();
            }
        }

        private void DrawMetricPanel(Rect rect, string header, string[] lines)
        {
            GUI.Box(rect, string.Empty);
            // 内缩防止文字贴面板边框
            GUI.Label(new Rect(rect.x + 12f, rect.y + 4f, rect.width - 24f, PanelHeaderHeight), header, _headerStyle);
            for (int i = 0; i < lines.Length; i++)
            {
                GUI.Label(new Rect(rect.x + 16f, rect.y + PanelHeaderHeight + i * PanelLineHeight, rect.width - 32f, PanelLineHeight), lines[i], _bodyStyle);
            }
        }

        private static void DrawBackground()
        {
            var prevColor = GUI.color;
            GUI.color = BackgroundColor;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prevColor;
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 26,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _titleStyle.normal.textColor = Color.white;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                alignment = TextAnchor.MiddleCenter
            };
            _headerStyle.normal.textColor = Color.white;

            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft
            };
            _bodyStyle.normal.textColor = Color.white;

            _bigStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                alignment = TextAnchor.MiddleCenter
            };
            _bigStyle.normal.textColor = Color.white;

            _smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleCenter
            };
            _smallStyle.normal.textColor = Color.white;

            _hintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _hintStyle.normal.textColor = Color.white;
        }
    }
}