using FPSFind.Engine;
using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>面板网格结算页（M1 临时 OnGUI）：3×2 指标面板 + 分项成绩 + 金色建议 + 双按钮。</summary>
    public class ResultsPage : MonoBehaviour
    {
        // 深色半透明底与各层级字色：静态只读，避免逐帧构造
        private static readonly Color BackgroundColor = new Color(0.04f, 0.05f, 0.08f, 0.92f);
        private static readonly Color SuggestionColor = new Color(1f, 0.84f, 0.35f, 1f);
        private static readonly Color PanelTitleColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        private static readonly Color PanelHintColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        private const float ContentWidth = 948f;
        private const float PanelWidth = 300f;
        private const float PanelHeight = 150f;
        private const float PanelGap = 12f;
        private const float WidePanelHeight = 64f;
        private const float TitleHeight = 48f;
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 40f;
        private const float ButtonGap = 24f;

        private TaskRunner _runner;
        private RoundPanelSet _panels;
        private AdviceBlocks _blocks;
        private bool _built;
        // 标题含轮名，进入 Finished 时与面板文案一并构建一次，OnGUI 内零拼接
        private string _title = string.Empty;
        private GUIStyle _titleStyle;
        private GUIStyle _panelTitleStyle;
        private GUIStyle _panelValueStyle;
        private GUIStyle _panelHintStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _suggestionStyle;

        private void Start()
        {
            _runner = FindObjectOfType<TaskRunner>();
        }

        private void OnGUI()
        {
            if (_runner == null || _runner.State != TaskState.Finished)
            {
                // 离开 Finished 即失效缓存，下一局重新构建
                _built = false;
                return;
            }
            // PSA 查找期间不显示训练结算页
            if (_runner.UiSuppressed)
            {
                _built = false;
                return;
            }

            if (!_built)
            {
                // 每轮一次的临时数组（非热路径，允许分配）：分段成绩来自 TaskRunner 预分配缓冲
                int segCount = _runner.SegmentCount;
                var segs = new SessionResult[segCount];
                var names = new string[segCount];
                for (int i = 0; i < segCount; i++)
                {
                    segs[i] = _runner.GetSegmentResult(i);
                    names[i] = _runner.GetSegmentName(i);
                }
                _panels = ResultPanels.Build(_runner.Result);
                // 分项成绩与综合建议沿用既有纯逻辑，只取 SegmentText / Suggestion
                _blocks = ResultAdvisor.BuildRound(_runner.Result, segs, segs.Length, names);
                _title = $"本轮结算 · {_runner.CurrentRoundName}";
                _built = true;
            }

            EnsureStyles();

            // 固定 Rect 布局（不用 GUILayout）：各 EventType 下坐标一致，按钮点击不漂移
            float x = (Screen.width - ContentWidth) * 0.5f;
            // 3×2 网格实际宽 924，在 948 内容列内居中（即屏幕居中）
            float gridWidth = PanelWidth * 3f + PanelGap * 2f;
            float gridX = (Screen.width - gridWidth) * 0.5f;
            float gridHeight = PanelHeight * 2f + PanelGap;
            float contentHeight = TitleHeight + PanelGap + gridHeight +
                PanelGap + WidePanelHeight + PanelGap + WidePanelHeight + PanelGap + ButtonHeight;
            float y = Mathf.Max(16f, (Screen.height - contentHeight) * 0.5f);

            var titleRect = new Rect(x, y, ContentWidth, TitleHeight);
            y += TitleHeight + PanelGap;
            float row1Y = y;
            float row2Y = y + PanelHeight + PanelGap;
            float col1X = gridX;
            float col2X = gridX + PanelWidth + PanelGap;
            float col3X = gridX + (PanelWidth + PanelGap) * 2f;

            var segmentRect = new Rect(x, row2Y + PanelHeight + PanelGap, ContentWidth, WidePanelHeight);
            var suggestionRect = new Rect(x, segmentRect.yMax + PanelGap, ContentWidth, WidePanelHeight);
            float buttonsY = suggestionRect.yMax + PanelGap;
            float buttonsX = (Screen.width - (ButtonWidth * 2f + ButtonGap)) * 0.5f;
            var restartRect = new Rect(buttonsX, buttonsY, ButtonWidth, ButtonHeight);
            var backRect = new Rect(buttonsX + ButtonWidth + ButtonGap, buttonsY, ButtonWidth, ButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                var prevColor = GUI.color;
                GUI.color = BackgroundColor;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUI.Label(titleRect, _title, _titleStyle);
                DrawMetricPanel(new Rect(col1X, row1Y, PanelWidth, PanelHeight), _panels.Score);
                DrawMetricPanel(new Rect(col2X, row1Y, PanelWidth, PanelHeight), _panels.Accuracy);
                DrawMetricPanel(new Rect(col3X, row1Y, PanelWidth, PanelHeight), _panels.Speed);
                DrawMetricPanel(new Rect(col1X, row2Y, PanelWidth, PanelHeight), _panels.Overshoot);
                DrawMetricPanel(new Rect(col2X, row2Y, PanelWidth, PanelHeight), _panels.Undershoot);
                DrawMetricPanel(new Rect(col3X, row2Y, PanelWidth, PanelHeight), _panels.Offset);

                GUI.Box(segmentRect, string.Empty);
                GUI.Label(new Rect(segmentRect.x + 12f, segmentRect.y, segmentRect.width - 24f, segmentRect.height),
                    _blocks.SegmentText, _bodyStyle);
                GUI.Box(suggestionRect, string.Empty);
                GUI.Label(suggestionRect, _blocks.Suggestion, _suggestionStyle);
            }

            // 按钮在所有 EventType 都执行，保证 MouseDown/Up 正常成对
            if (GUI.Button(restartRect, "再来一局"))
            {
                _runner.Restart();
            }
            if (GUI.Button(backRect, "返回选择"))
            {
                _runner.BackToIdle();
            }
        }

        // 单面板画法：底盒 + 左上标题 + 中央大数值 + 底部一行解读
        private void DrawMetricPanel(Rect rect, MetricPanel panel)
        {
            GUI.Box(rect, string.Empty);
            GUI.Label(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, 20f), panel.Title, _panelTitleStyle);
            GUI.Label(new Rect(rect.x, rect.y + 28f, rect.width, 64f), panel.Value, _panelValueStyle);
            GUI.Label(new Rect(rect.x + 12f, rect.y + rect.height - 42f, rect.width - 24f, 34f), panel.Hint, _panelHintStyle);
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _titleStyle.normal.textColor = Color.white;

            _panelTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.UpperLeft
            };
            _panelTitleStyle.normal.textColor = PanelTitleColor;

            _panelValueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 32,
                alignment = TextAnchor.MiddleCenter
            };
            _panelValueStyle.normal.textColor = Color.white;

            _panelHintStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.UpperLeft,
                wordWrap = true
            };
            _panelHintStyle.normal.textColor = PanelHintColor;

            _bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _bodyStyle.normal.textColor = Color.white;

            _suggestionStyle = new GUIStyle(_bodyStyle)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleCenter
            };
            _suggestionStyle.normal.textColor = SuggestionColor;
        }
    }
}