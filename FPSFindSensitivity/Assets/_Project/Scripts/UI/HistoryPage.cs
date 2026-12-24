using System;
using FPSFind.Engine;
using FPSFind.Pure;
using UnityEngine;

namespace FPSFind.UI
{
    /// <summary>历史成绩页（面板网格）：三统计面板 + 宽记录列表 + 返回首页；数据与文案只在 Open 时构建一次，OnGUI 零 GC。</summary>
    public class HistoryPage : MonoBehaviour
    {
        private static readonly Color BackgroundColor = new Color(0.04f, 0.05f, 0.08f, 0.96f);
        private static readonly Color NoteColor = new Color(0.75f, 0.78f, 0.82f, 1f);
        private static readonly Color RowColor = new Color(0.85f, 0.85f, 0.85f, 1f);

        private const float PanelWidth = 300f;
        private const float PanelHeight = 140f;
        private const float Gap = 16f;
        private const float GridWidth = PanelWidth * 3f + Gap * 2f; // 932
        private const float ListHeight = 300f;
        private const float TitleHeight = 48f;
        private const float ButtonWidth = 200f;
        private const float ButtonHeight = 40f;
        private const float Pad = 16f;

        private const int MaxRows = 8;
        // 记录列表 5 列固定 x 偏移（相对宽面板左缘）
        private const float ColDate = 16f;
        private const float ColMode = 180f;
        private const float ColAccuracy = 360f;
        private const float ColScore = 520f;
        private const float ColCm = 680f;
        private const float HeaderTop = 44f;
        private const float RowTop = 76f;
        private const float RowHeight = 26f;

        private const string EmptyListText = "暂无记录，先去打一局或查找一次";

        private TaskRunner _runner;
        private FinderController _finder;
        private SettingsPage _settings;

        // 全部显示字符串只在 Open 时构建；数组随组件创建一次，Open 复用不重复分配
        private string _sessionsValue = string.Empty;
        private string _sessionsNote = string.Empty;
        private string _intervalValue = string.Empty;
        private string _intervalNote = string.Empty;
        private string _recentValue = string.Empty;
        private string _recentNote = string.Empty;
        private readonly string[] _rowDate = new string[MaxRows];
        private readonly string[] _rowMode = new string[MaxRows];
        private readonly string[] _rowAccuracy = new string[MaxRows];
        private readonly string[] _rowScore = new string[MaxRows];
        private readonly string[] _rowCm = new string[MaxRows];
        private int _rowCount;

        private GUIStyle _titleStyle;
        private GUIStyle _panelTitleStyle;
        private GUIStyle _valueStyle;
        private GUIStyle _noteStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _rowStyle;

        /// <summary>历史页是否打开。</summary>
        public bool IsOpen { get; private set; }

        /// <summary>打开历史页：读 history 与 settings 各一次，构建全部显示字符串。</summary>
        public void Open()
        {
            var data = PersistenceService.Load<HistoryData>(PersistenceService.HistoryPath);
            var settings = PersistenceService.Load<AppSettings>(PersistenceService.SettingsPath);

            // 面板 1：累计局数
            int total = HistoryAnalysis.CountSessions(data);
            int finderCount = HistoryAnalysis.CountByMode(data, "quick") + HistoryAnalysis.CountByMode(data, "normal");
            int trainingCount = HistoryAnalysis.CountByMode(data, "training");
            _sessionsValue = total.ToString();
            _sessionsNote = $"查找 {finderCount} 次 · 训练 {trainingCount} 次";

            // 面板 2：最新推荐区间（双游戏换算用 Open 时读到的 DPI）
            if (HistoryAnalysis.LatestFinderInterval(data, out double center, out double low, out double high))
            {
                double cs2 = GameProfiles.ToGameSensitivity("cs2", settings.dpi, center);
                double val = GameProfiles.ToGameSensitivity("valorant", settings.dpi, center);
                _intervalValue = $"{center:F2} cm/360";
                _intervalNote = $"[{low:F2}, {high:F2}] · CS2 {cs2:F3} / Val {val:F3}";
            }
            else
            {
                _intervalValue = "—";
                _intervalNote = "暂无查找记录";
            }

            // 面板 3：近期状态（空历史大数字兜底 "—"）
            _recentValue = total > 0 ? $"{HistoryAnalysis.AverageAccuracy(data, 10) * 100:F1}%" : "—";
            _recentNote = $"近 10 局平均命中率 · 最高分 {HistoryAnalysis.BestScore(data)}";

            // 记录列表：最多 8 行 × 5 列，日期解析只在此处做一次
            _rowCount = 0;
            for (int i = 0; i < MaxRows; i++)
            {
                SessionRecord rec = HistoryAnalysis.GetRecent(data, i);
                if (rec == null) break;

                _rowDate[i] = DateTime.TryParse(rec.date, out DateTime dt)
                    ? dt.ToLocalTime().ToString("MM-dd HH:mm")
                    : "--";
                switch (rec.mode)
                {
                    case "quick": _rowMode[i] = "快速查找"; break;
                    case "normal": _rowMode[i] = "正常查找"; break;
                    case "training": _rowMode[i] = "自由训练"; break;
                    default: _rowMode[i] = rec.mode; break;
                }
                _rowAccuracy[i] = $"{rec.result.Accuracy * 100:F1}%";
                _rowScore[i] = rec.result.Score.ToString();
                if (rec.mode == "training")
                {
                    // 训练局用实际 cm/360；0 = 未知
                    _rowCm[i] = rec.playedCmPer360 > 0 ? $"{rec.playedCmPer360:F2}" : "—";
                }
                else
                {
                    _rowCm[i] = $"{rec.centerCmPer360:F2}";
                }
                _rowCount++;
            }

            IsOpen = true;
        }

        /// <summary>关闭历史页。</summary>
        public void Close()
        {
            IsOpen = false;
        }

        private void Start()
        {
            _runner = FindObjectOfType<TaskRunner>();
            _finder = FindObjectOfType<FinderController>();
            _settings = FindObjectOfType<SettingsPage>();
        }

        private void Update()
        {
            // 空格开局 / 查找启动时自动关页防残留；每帧仅布尔与枚举比较，零 GC
            if (IsOpen && (_runner == null || _runner.State != TaskState.Idle || (_finder != null && _finder.IsActive)))
            {
                Close();
            }
        }

        private void OnGUI()
        {
            if (!IsOpen) return;
            if (_runner == null || _runner.UiSuppressed || _runner.State != TaskState.Idle) return;
            if (_finder != null && _finder.IsActive) return;
            if (_settings != null && _settings.IsOpen) return;

            EnsureStyles();

            // 固定 Rect 布局：各 EventType 下坐标一致，按钮点击不漂移
            float x = (Screen.width - GridWidth) * 0.5f;
            float contentHeight = TitleHeight + PanelHeight + ListHeight + ButtonHeight + Gap * 3f;
            float y = Mathf.Max(16f, (Screen.height - contentHeight) * 0.5f);

            var titleRect = new Rect(x, y, GridWidth, TitleHeight);
            float row1Y = y + TitleHeight + Gap;
            var panel1 = new Rect(x, row1Y, PanelWidth, PanelHeight);
            var panel2 = new Rect(x + PanelWidth + Gap, row1Y, PanelWidth, PanelHeight);
            var panel3 = new Rect(x + (PanelWidth + Gap) * 2f, row1Y, PanelWidth, PanelHeight);
            var listRect = new Rect(x, row1Y + PanelHeight + Gap, GridWidth, ListHeight);
            var backRect = new Rect((Screen.width - ButtonWidth) * 0.5f, listRect.yMax + Gap, ButtonWidth, ButtonHeight);

            if (Event.current.type == EventType.Repaint)
            {
                var prevColor = GUI.color;
                GUI.color = BackgroundColor;
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = prevColor;

                GUI.Label(titleRect, "历史成绩", _titleStyle);

                DrawStatPanel(panel1, "累计局数", _sessionsValue, _sessionsNote);
                DrawStatPanel(panel2, "最新推荐区间", _intervalValue, _intervalNote);
                DrawStatPanel(panel3, "近期状态", _recentValue, _recentNote);

                GUI.Box(listRect, string.Empty);
                GUI.Label(new Rect(listRect.x + Pad, listRect.y + 10f, listRect.width - Pad * 2f, 24f),
                    "最近记录（最多 8 条）", _panelTitleStyle);

                if (_rowCount == 0)
                {
                    GUI.Label(new Rect(listRect.x + Pad, listRect.y + HeaderTop, listRect.width - Pad * 2f, 24f),
                        EmptyListText, _noteStyle);
                }
                else
                {
                    float headerY = listRect.y + HeaderTop;
                    GUI.Label(new Rect(listRect.x + ColDate, headerY, 150f, 24f), "日期", _headerStyle);
                    GUI.Label(new Rect(listRect.x + ColMode, headerY, 160f, 24f), "模式", _headerStyle);
                    GUI.Label(new Rect(listRect.x + ColAccuracy, headerY, 140f, 24f), "命中率", _headerStyle);
                    GUI.Label(new Rect(listRect.x + ColScore, headerY, 140f, 24f), "得分", _headerStyle);
                    GUI.Label(new Rect(listRect.x + ColCm, headerY, 220f, 24f), "cm/360", _headerStyle);

                    for (int i = 0; i < _rowCount; i++)
                    {
                        float rowY = listRect.y + RowTop + RowHeight * i;
                        GUI.Label(new Rect(listRect.x + ColDate, rowY, 150f, 24f), _rowDate[i], _rowStyle);
                        GUI.Label(new Rect(listRect.x + ColMode, rowY, 160f, 24f), _rowMode[i], _rowStyle);
                        GUI.Label(new Rect(listRect.x + ColAccuracy, rowY, 140f, 24f), _rowAccuracy[i], _rowStyle);
                        GUI.Label(new Rect(listRect.x + ColScore, rowY, 140f, 24f), _rowScore[i], _rowStyle);
                        GUI.Label(new Rect(listRect.x + ColCm, rowY, 220f, 24f), _rowCm[i], _rowStyle);
                    }
                }
            }

            // 按钮在所有 EventType 都执行，保证 MouseDown/Up 成对
            if (GUI.Button(backRect, "返回首页"))
            {
                Close();
            }
        }

        // 统计面板统一三段式：标题 + 大号数值 + 一行解读（ARCHITECTURE §7）
        private void DrawStatPanel(Rect p, string title, string value, string note)
        {
            GUI.Box(p, string.Empty);
            GUI.Label(new Rect(p.x + Pad, p.y + 10f, p.width - Pad * 2f, 24f), title, _panelTitleStyle);
            GUI.Label(new Rect(p.x + Pad, p.y + 40f, p.width - Pad * 2f, 48f), value, _valueStyle);
            GUI.Label(new Rect(p.x + Pad, p.y + 96f, p.width - Pad * 2f, 34f), note, _noteStyle);
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                alignment = TextAnchor.MiddleCenter
            };
            _titleStyle.normal.textColor = Color.white;

            _panelTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                alignment = TextAnchor.MiddleLeft
            };
            _panelTitleStyle.normal.textColor = Color.white;

            _valueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                alignment = TextAnchor.MiddleLeft
            };
            _valueStyle.normal.textColor = Color.white;

            _noteStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = true
            };
            _noteStyle.normal.textColor = NoteColor;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft
            };
            _headerStyle.normal.textColor = Color.white;

            _rowStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleLeft
            };
            _rowStyle.normal.textColor = RowColor;
        }
    }
}