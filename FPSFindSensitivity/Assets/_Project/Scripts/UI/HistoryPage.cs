using System;
using FPSFind.Engine;
using FPSFind.Pure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>历史成绩页（uGUI，GraphiteAmber）：三统计面板 + 双曲线面板 + 记录列表 + 返回首页；
    /// IO/字符串/图表数据只在 Open 时构建一次，Update 仅布尔守卫零 GC。</summary>
    public class HistoryPage : MonoBehaviour
    {
        // 布局常量（spec §7.2，1920×1080 参考分辨率，内容列 1200 居中，间距 16）
        private const float ColumnWidth = 1200f;
        private const float TitleHeight = 44f;
        private const float TitleLineHeight = 2f;
        private const float TitleGap = 8f;
        private const float Gap = 16f;
        private const float StatPanelWidth = 389f;
        private const float StatPanelHeight = 140f;
        private const float ChartPanelWidth = 592f;
        private const float ChartPanelHeight = 280f;
        private const float ChartLeft = 56f;
        private const float ChartTop = 44f;
        private const float ChartWidth = 520f;
        private const float ChartHeight = 200f;
        private const float TickX = 8f;
        private const float TickWidth = 44f;
        private const float TickHeight = 20f;
        private const float ListPanelHeight = 292f;
        private const float ButtonWidth = 200f;
        private const float ButtonHeight = 52f;
        private const float Pad = 16f;
        private const float ColumnHeight = TitleHeight + TitleGap + TitleLineHeight + Gap
            + StatPanelHeight + Gap + ChartPanelHeight + Gap + ListPanelHeight + Gap + ButtonHeight;

        private const int MaxRows = 8;
        private const int MaxPoints = 30;
        // 记录列表 5 列固定 x 偏移与列宽（spec §7.2）
        private const float ColDate = 16f;
        private const float ColMode = 200f;
        private const float ColAccuracy = 420f;
        private const float ColScore = 620f;
        private const float ColCm = 840f;
        private const float HeaderTop = 44f;
        private const float RowTop = 76f;
        private const float RowHeight = 26f;

        private const string EmptyListText = "暂无记录，先去打一局或查找一次";
        private const string CmGuideText = "再打几局，这里会出现你的收敛曲线";
        private const string AccGuideText = "再打几局，这里会出现你的命中率趋势";

        private static readonly string[] StatTitles = { "累计局数", "最新推荐区间", "近期状态" };
        private static readonly string[] HeaderTexts = { "日期", "模式", "命中率", "得分", "cm/360" };
        private static readonly float[] ColX = { ColDate, ColMode, ColAccuracy, ColScore, ColCm };
        private static readonly float[] ColWidths = { 168f, 204f, 184f, 204f, 344f };

        private TaskRunner _runner;
        private FinderController _finder;
        private SettingsPage _settings;

        private GameObject _canvasRoot;
        private Canvas _canvas;
        private GameObject _ownedEventSystem;
        private bool _visible;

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

        private readonly TextMeshProUGUI[] _statValues = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _statNotes = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _rowDateLabels = new TextMeshProUGUI[MaxRows];
        private readonly TextMeshProUGUI[] _rowModeLabels = new TextMeshProUGUI[MaxRows];
        private readonly TextMeshProUGUI[] _rowAccuracyLabels = new TextMeshProUGUI[MaxRows];
        private readonly TextMeshProUGUI[] _rowScoreLabels = new TextMeshProUGUI[MaxRows];
        private readonly TextMeshProUGUI[] _rowCmLabels = new TextMeshProUGUI[MaxRows];
        private RectTransform _headerRow;
        private TextMeshProUGUI _emptyLabel;

        private LineChart _cmChart;
        private LineChart _accChart;
        private readonly TextMeshProUGUI[] _cmTicks = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _accTicks = new TextMeshProUGUI[3];
        private TextMeshProUGUI _cmGuide;
        private TextMeshProUGUI _accGuide;

        // 曲线数据缓冲（预分配；IO 与填充只在 Open，热路径零分配）
        private readonly HistoryPoint[] _points = new HistoryPoint[MaxPoints];
        private readonly float[] _cmValues = new float[MaxPoints];
        private readonly float[] _bandLow = new float[MaxPoints];
        private readonly float[] _bandHigh = new float[MaxPoints];
        private readonly float[] _accValues = new float[MaxPoints];

        /// <summary>历史页是否打开。</summary>
        public bool IsOpen { get; private set; }

        /// <summary>打开历史页：读 history 与 settings 各一次，构建全部显示字符串与曲线数据。</summary>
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

            // 文案推送到 uGUI（字符串构建只在 Open，逐帧路径零分配）
            _statValues[0].text = _sessionsValue;
            _statNotes[0].text = _sessionsNote;
            _statValues[1].text = _intervalValue;
            _statNotes[1].text = _intervalNote;
            _statValues[2].text = _recentValue;
            _statNotes[2].text = _recentNote;

            _headerRow.gameObject.SetActive(_rowCount > 0);
            _emptyLabel.gameObject.SetActive(_rowCount == 0);
            for (int i = 0; i < MaxRows; i++)
            {
                bool on = i < _rowCount;
                _rowDateLabels[i].gameObject.SetActive(on);
                _rowModeLabels[i].gameObject.SetActive(on);
                _rowAccuracyLabels[i].gameObject.SetActive(on);
                _rowScoreLabels[i].gameObject.SetActive(on);
                _rowCmLabels[i].gameObject.SetActive(on);
                if (!on) continue;
                _rowDateLabels[i].text = _rowDate[i];
                _rowModeLabels[i].text = _rowMode[i];
                _rowAccuracyLabels[i].text = _rowAccuracy[i];
                _rowScoreLabels[i].text = _rowScore[i];
                _rowCmLabels[i].text = _rowCm[i];
            }

            BuildCharts(data);

            IsOpen = true;
        }

        /// <summary>关闭历史页。</summary>
        public void Close()
        {
            IsOpen = false;
        }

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

            // 守卫结果与上帧不同才切 canvas.enabled（HomePage 模式，平时仅布尔比较零 GC）
            bool visible = IsOpen && _runner != null && !_runner.UiSuppressed && _runner.State == TaskState.Idle
                && !(_finder != null && _finder.IsActive)
                && !(_settings != null && _settings.IsOpen);
            if (visible != _visible)
            {
                _canvas.enabled = visible;
                _visible = visible;
            }
        }

        private void OnDestroy()
        {
            // 只清理自建对象；场景中已有的 EventSystem 不动
            if (_canvasRoot != null)
            {
                Destroy(_canvasRoot);
            }
            if (_ownedEventSystem != null)
            {
                Destroy(_ownedEventSystem);
            }
        }

        // 曲线数据（spec §7.3）：IO 已读一次，此处只做预分配缓冲填充与 Setter 调用
        private void BuildCharts(HistoryData data)
        {
            int n = HistoryAnalysis.RecentSeries(data, MaxPoints, _points);

            // 收敛曲线：只取 cmPer360>0 的点；查找局有效区间画带，其余 low=high=值（零高度带不可见）
            int cmCount = 0;
            for (int i = 0; i < n; i++)
            {
                var p = _points[i];
                if (p.cmPer360 <= 0.0) continue;
                _cmValues[cmCount] = (float)p.cmPer360;
                bool hasBand = p.isFinder && p.lowCmPer360 > 0.0 && p.highCmPer360 > 0.0;
                _bandLow[cmCount] = hasBand ? (float)p.lowCmPer360 : (float)p.cmPer360;
                _bandHigh[cmCount] = hasBand ? (float)p.highCmPer360 : (float)p.cmPer360;
                cmCount++;
            }

            if (cmCount >= 2)
            {
                float min = _cmValues[0];
                float max = _cmValues[0];
                for (int i = 1; i < cmCount; i++)
                {
                    if (_cmValues[i] < min) min = _cmValues[i];
                    if (_cmValues[i] > max) max = _cmValues[i];
                }
                // 极值上下各扩 5%（按极差）；范围不足 1 时以中心 ±0.5 展开
                float pad = (max - min) * 0.05f;
                min -= pad;
                max += pad;
                if (max - min < 1f)
                {
                    float mid = (max + min) * 0.5f;
                    min = mid - 0.5f;
                    max = mid + 0.5f;
                }
                _cmChart.SetSeries(_cmValues, cmCount, min, max);
                _cmChart.SetBand(_bandLow, _bandHigh, cmCount);
                _cmChart.SetAverage(float.NaN);
                _cmTicks[0].text = max.ToString("F1");
                _cmTicks[1].text = ((max + min) * 0.5f).ToString("F1");
                _cmTicks[2].text = min.ToString("F1");
            }
            else
            {
                _cmChart.SetSeries(null, 0, 0f, 1f);
            }
            _cmGuide.gameObject.SetActive(cmCount < 2);
            // 点数不足时刻度无定义，随引导文案隐藏
            for (int i = 0; i < 3; i++) _cmTicks[i].gameObject.SetActive(cmCount >= 2);

            // 命中率趋势：全部 n 点，Y 轴固定 0..1；均值虚线 = 近 10 局平均（n==0 隐藏）
            for (int i = 0; i < n; i++) _accValues[i] = (float)_points[i].accuracy;
            _accChart.SetSeries(_accValues, n, 0f, 1f);
            _accChart.SetBand(null, null, 0);
            _accChart.SetAverage(n >= 1 ? (float)HistoryAnalysis.AverageAccuracy(data, 10) : float.NaN);
            _accGuide.gameObject.SetActive(n < 2);
        }

        private void BuildUi()
        {
            _canvas = UiKit.CreateCanvas("HistoryCanvas", 10);
            _canvasRoot = _canvas.gameObject;
            _canvas.enabled = false; // Start 找到依赖后由 Update 守卫首次点亮，避免空引用闪烁
            // 场景已有 EventSystem 则复用（返回 null）；自建才在 OnDestroy 清理
            _ownedEventSystem = UiKit.EnsureEventSystem();

            // 全屏背景（拉伸锚点）
            var background = UiKit.CreateImage("Background", _canvasRoot.transform, UiTheme.Background);
            UiKit.Stretch(background.rectTransform);

            // 中央列：固定 anchoredPosition/sizeDelta 布局，不用 LayoutGroup
            var column = UiKit.CreateRect("Column", _canvasRoot.transform);
            column.anchorMin = new Vector2(0.5f, 0.5f);
            column.anchorMax = new Vector2(0.5f, 0.5f);
            column.pivot = new Vector2(0.5f, 0.5f);
            column.anchoredPosition = Vector2.zero;
            column.sizeDelta = new Vector2(ColumnWidth, ColumnHeight);

            float y = 0f;
            var title = UiKit.CreateText("Title", column, "历史成绩", UiTheme.FontTitle, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            UiKit.PlaceTop(title.rectTransform, y, ColumnWidth, TitleHeight);
            y += TitleHeight + TitleGap;
            var titleLine = UiKit.CreateImage("TitleLine", column, UiTheme.Accent);
            UiKit.PlaceTop(titleLine.rectTransform, y, ColumnWidth, TitleLineHeight);
            y += TitleLineHeight + Gap;

            // 行 1：三统计面板（标题左上 + 大数值 + 解读自动换行）
            for (int i = 0; i < 3; i++)
            {
                var panel = UiKit.CreatePanel($"StatPanel{i}", column, StatPanelWidth, StatPanelHeight, false);
                PlaceTopLeft(panel.rectTransform, i * (StatPanelWidth + Gap), y, StatPanelWidth, StatPanelHeight);

                var panelTitle = UiKit.CreateText("Title", panel.rectTransform, StatTitles[i], UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
                PlaceTopLeft(panelTitle.rectTransform, Pad, 10f, StatPanelWidth - Pad * 2f, 20f);
                _statValues[i] = UiKit.CreateNumber("Value", panel.rectTransform, string.Empty, UiTheme.FontBigNumber, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
                PlaceTopLeft(_statValues[i].rectTransform, Pad, 40f, StatPanelWidth - Pad * 2f, 48f);
                _statNotes[i] = UiKit.CreateText("Note", panel.rectTransform, string.Empty, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.TopLeft);
                PlaceTopLeft(_statNotes[i].rectTransform, Pad, 96f, StatPanelWidth - Pad * 2f, 34f);
            }
            y += StatPanelHeight + Gap;

            // 行 2：双曲线面板（左收敛曲线 / 右命中率趋势）
            _cmChart = BuildChartPanel(column, 0f, y, "灵敏度收敛曲线（近 30 局）", CmGuideText, _cmTicks, out _cmGuide);
            _accChart = BuildChartPanel(column, ChartPanelWidth + Gap, y, "命中率趋势（近 30 局）", AccGuideText, _accTicks, out _accGuide);
            // 右图 Y 轴固定 0..1，刻度为常量
            _accTicks[0].text = "100%";
            _accTicks[1].text = "50%";
            _accTicks[2].text = "0%";
            y += ChartPanelHeight + Gap;

            // 行 3：记录面板（标题 + 表头 + 8 行 × 5 列 + 空列表兜底）
            var listPanel = UiKit.CreatePanel("RecordPanel", column, ColumnWidth, ListPanelHeight, false);
            PlaceTopLeft(listPanel.rectTransform, 0f, y, ColumnWidth, ListPanelHeight);
            var listTitle = UiKit.CreateText("Title", listPanel.rectTransform, "最近记录（最多 8 条）", UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(listTitle.rectTransform, Pad, 10f, 400f, 24f);

            // 表头容器铺满面板，子标签坐标与面板左上对齐；空列表时整体隐藏
            _headerRow = UiKit.CreateRect("Header", listPanel.rectTransform);
            UiKit.Stretch(_headerRow);
            for (int c = 0; c < 5; c++)
            {
                var header = UiKit.CreateText($"Header{c}", _headerRow, HeaderTexts[c], UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
                PlaceTopLeft(header.rectTransform, ColX[c], HeaderTop, ColWidths[c], 20f);
            }

            for (int i = 0; i < MaxRows; i++)
            {
                float ry = RowTop + RowHeight * i;
                _rowDateLabels[i] = CreateRowLabel(listPanel.rectTransform, $"Date{i}", ColDate, ry, ColWidths[0]);
                _rowModeLabels[i] = CreateRowLabel(listPanel.rectTransform, $"Mode{i}", ColMode, ry, ColWidths[1]);
                _rowAccuracyLabels[i] = CreateRowLabel(listPanel.rectTransform, $"Accuracy{i}", ColAccuracy, ry, ColWidths[2]);
                _rowScoreLabels[i] = CreateRowLabel(listPanel.rectTransform, $"Score{i}", ColScore, ry, ColWidths[3]);
                _rowCmLabels[i] = CreateRowLabel(listPanel.rectTransform, $"Cm{i}", ColCm, ry, ColWidths[4]);
            }

            _emptyLabel = UiKit.CreateText("Empty", listPanel.rectTransform, EmptyListText, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(_emptyLabel.rectTransform, Pad, HeaderTop, ColumnWidth - Pad * 2f, 24f);
            _emptyLabel.gameObject.SetActive(false);
            y += ListPanelHeight + Gap;

            // 返回按钮：列底部水平居中，动作 = Close()
            var back = UiKit.CreateButton("BackButton", column, "返回首页", ButtonWidth, ButtonHeight, Close);
            UiKit.PlaceTop((RectTransform)back.transform, y, ButtonWidth, ButtonHeight);
        }

        // 曲线面板：标题 + LineChart(56,-44,520,200) + 左侧 3 刻度（对齐图顶/中/底）+ 引导文案（Open 时 SetActive）
        private LineChart BuildChartPanel(RectTransform parent, float left, float top, string titleText, string guideText,
            TextMeshProUGUI[] ticks, out TextMeshProUGUI guide)
        {
            var panel = UiKit.CreatePanel("ChartPanel", parent, ChartPanelWidth, ChartPanelHeight, false);
            PlaceTopLeft(panel.rectTransform, left, top, ChartPanelWidth, ChartPanelHeight);

            var panelTitle = UiKit.CreateText("Title", panel.rectTransform, titleText, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(panelTitle.rectTransform, Pad, 10f, ChartPanelWidth - Pad * 2f, 24f);

            var chart = UiKit.CreateRect("Chart", panel.rectTransform).gameObject.AddComponent<LineChart>();
            chart.raycastTarget = false;
            PlaceTopLeft(chart.rectTransform, ChartLeft, ChartTop, ChartWidth, ChartHeight);

            for (int i = 0; i < 3; i++)
            {
                ticks[i] = UiKit.CreateText($"Tick{i}", panel.rectTransform, string.Empty, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineRight);
                var rect = ticks[i].rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = new Vector2(TickX, -(ChartTop + ChartHeight * 0.5f * i));
                rect.sizeDelta = new Vector2(TickWidth, TickHeight);
            }

            guide = UiKit.CreateText("Guide", panel.rectTransform, guideText, UiTheme.FontBody, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            PlaceTopLeft(guide.rectTransform, ChartLeft, ChartTop, ChartWidth, ChartHeight);
            guide.gameObject.SetActive(false);
            return chart;
        }

        private static TextMeshProUGUI CreateRowLabel(RectTransform parent, string name, float x, float top, float width)
        {
            var label = UiKit.CreateText(name, parent, string.Empty, UiTheme.FontHint, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(label.rectTransform, x, top, width, 24f);
            label.gameObject.SetActive(false);
            return label;
        }

        private static void PlaceTopLeft(RectTransform rect, float left, float top, float width, float height)
        {
            // 以父左上为基准的固定坐标（ResultsPage 同款）：各分辨率下布局一致
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, -top);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}