using FPSFind.Engine;
using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>全屏分块结算页（M1 临时 OnGUI；正式 uGUI 由后续 UI spec 替换）。</summary>
    public class ResultsPage : MonoBehaviour
    {
        // 深色半透明底与建议块字色：静态只读，避免逐帧构造
        private static readonly Color BackgroundColor = new Color(0.04f, 0.05f, 0.08f, 0.92f);
        private static readonly Color SuggestionColor = new Color(1f, 0.84f, 0.35f, 1f);

        private const float ColumnWidth = 640f;
        private const float CardHeight = 64f;
        private const float SuggestionHeight = 80f;
        private const float CardGap = 8f;
        private const float TitleHeight = 48f;
        private const float ButtonWidth = 160f;
        private const float ButtonHeight = 40f;
        private const float ButtonGap = 24f;

        private TaskRunner _runner;
        private AdviceBlocks _blocks;
        private bool _built;
        // 标题含任务名，进入 Finished 时与文案一并构建一次，OnGUI 内零拼接
        private string _title = string.Empty;
        private GUIStyle _titleStyle;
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
                _blocks = ResultAdvisor.BuildRound(_runner.Result, segs, segs.Length, names);
                _title = $"本轮结算 · {_runner.CurrentRoundName}";
                _built = true;
            }

            EnsureStyles();

            // 固定 Rect 布局（不用 GUILayout）：各 EventType 下坐标一致，按钮点击不漂移
            float x = (Screen.width - ColumnWidth) * 0.5f;
            float cardsHeight = CardHeight * 6f + SuggestionHeight + CardGap * 6f;
            float contentHeight = TitleHeight + CardGap * 2f + cardsHeight + CardGap * 2f + ButtonHeight;
            float y = Mathf.Max(16f, (Screen.height - contentHeight) * 0.5f);

            var titleRect = new Rect(x, y, ColumnWidth, TitleHeight);
            y += TitleHeight + CardGap * 2f;

            var scoreRect = new Rect(x, y, ColumnWidth, CardHeight);
            y += CardHeight + CardGap;
            var speedRect = new Rect(x, y, ColumnWidth, CardHeight);
            y += CardHeight + CardGap;
            var overshootRect = new Rect(x, y, ColumnWidth, CardHeight);
            y += CardHeight + CardGap;
            var undershootRect = new Rect(x, y, ColumnWidth, CardHeight);
            y += CardHeight + CardGap;
            var offsetRect = new Rect(x, y, ColumnWidth, CardHeight);
            y += CardHeight + CardGap;
            var segmentRect = new Rect(x, y, ColumnWidth, CardHeight);
            y += CardHeight + CardGap;
            var suggestionRect = new Rect(x, y, ColumnWidth, SuggestionHeight);
            y += SuggestionHeight + CardGap * 2f;

            float buttonsX = (Screen.width - (ButtonWidth * 2f + ButtonGap)) * 0.5f;
            var restartRect = new Rect(buttonsX, y, ButtonWidth, ButtonHeight);
            var backRect = new Rect(buttonsX + ButtonWidth + ButtonGap, y, ButtonWidth, ButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                var prevColor = GUI.color;
                GUI.color = BackgroundColor;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUI.Label(titleRect, _title, _titleStyle);
                DrawCard(scoreRect, _blocks.ScoreText);
                DrawCard(speedRect, _blocks.SpeedText);
                DrawCard(overshootRect, _blocks.OvershootText);
                DrawCard(undershootRect, _blocks.UndershootText);
                DrawCard(offsetRect, _blocks.OffsetText);
                DrawCard(segmentRect, _blocks.SegmentText);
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

        private void DrawCard(Rect rect, string text)
        {
            GUI.Box(rect, string.Empty);
            // 内缩 12px 防止文字贴卡片边框
            GUI.Label(new Rect(rect.x + 12f, rect.y, rect.width - 24f, rect.height), text, _bodyStyle);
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