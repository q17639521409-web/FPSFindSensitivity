using FPSFind.Engine;
using FPSFind.Pure;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FPSFind.UI
{
    /// <summary>结算页（uGUI，GraphiteAmber 战术仪表）：英雄区大得分 count-up + 3×2 指标面板 + 六维雷达图 + 分项条形图 + 建议面板 + 新纪录角标 + 双按钮。</summary>
    public class ResultsPage : MonoBehaviour
    {
        // 布局常量（spec §4，1920×1080 参考分辨率，内容列 1200 居中，间距统一 16）
        private const float ColumnWidth = 1200f;
        private const float TitleHeight = 44f;
        private const float HeroHeight = 130f;
        private const float MiddleHeight = 264f;
        private const float SegmentHeight = 150f;
        private const float SuggestionHeight = 64f;
        private const float MetricWidth = 280f;
        private const float MetricHeight = 126f;
        private const float MetricGap = 12f;
        private const float RadarPanelWidth = 320f;
        private const float RadarSize = 220f;
        private const float ButtonWidth = 240f;
        private const float ButtonGap = 24f;
        private const float Inset = 12f;
        private const int SegmentRows = 4;
        private const float CountUpDuration = 0.5f;

        // 雷达轴标签（轴序自顶部顺时针，spec §4）；静态只读，零逐帧分配
        private static readonly string[] RadarLabels = { "命中", "速度", "稳定", "到位", "落点", "时机" };

        private TaskRunner _runner;
        private GameObject _canvasRoot;
        private Canvas _canvas;
        private GameObject _ownedEventSystem;
        private bool _visible;
        private bool _built;

        private TextMeshProUGUI _title;
        private TextMeshProUGUI _recordBadge;
        private TextMeshProUGUI _heroScore;
        private TextMeshProUGUI _heroSub;
        private TextMeshProUGUI _suggestion;
        private BarChart _bars;
        private RadarChart _radar;
        private readonly TextMeshProUGUI[] _metricTitles = new TextMeshProUGUI[6];
        private readonly TextMeshProUGUI[] _metricValues = new TextMeshProUGUI[6];
        private readonly TextMeshProUGUI[] _metricHints = new TextMeshProUGUI[6];
        private readonly TextMeshProUGUI[] _segmentNames = new TextMeshProUGUI[SegmentRows];
        private readonly TextMeshProUGUI[] _segmentValues = new TextMeshProUGUI[SegmentRows];

        // count-up 状态：Update 仅浮点计时，整数值变化才 ToString（spec §5.6）
        private bool _countActive;
        private float _countTime;
        private int _countTarget;
        private int _countShown;

        // 图表数据缓冲（预分配；Rebuild 填充后 SetData，热路径零分配）
        private readonly float[] _radarValues = new float[6];
        private readonly float[] _barScores = new float[8];
        private readonly float[] _barFractions = new float[8];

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
        }

        private void Update()
        {
            // 守卫结果与上帧不同才切 canvas.enabled（平时仅布尔比较，零 GC）
            bool visible = _runner != null && _runner.State == TaskState.Finished && !_runner.UiSuppressed;
            if (visible != _visible)
            {
                _canvas.enabled = visible;
                _visible = visible;
                if (visible)
                {
                    // 进入可见且未构建：每局重建一次（IO/字符串/集合分配只在此处）
                    if (!_built) Rebuild();
                }
                else
                {
                    // 离开 Finished 或 UiSuppressed 置位：失效缓存，下局重建
                    _built = false;
                    _countActive = false;
                }
            }
            if (_countActive) UpdateCountUp();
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

        // 每局一次：读 runner 分段数据 → Pure 文案 → 读一次历史判新纪录 → 构建全部字符串 → SetData 两图表
        private void Rebuild()
        {
            var r = _runner.Result;
            int segCount = _runner.SegmentCount;
            // 每轮一次的临时数组（非热路径，允许分配）：分段成绩来自 TaskRunner 预分配缓冲
            var segs = new SessionResult[segCount];
            var names = new string[segCount];
            for (int i = 0; i < segCount; i++)
            {
                segs[i] = _runner.GetSegmentResult(i);
                names[i] = _runner.GetSegmentName(i);
            }
            var panels = ResultPanels.Build(r);
            var blocks = ResultAdvisor.BuildRound(r, segs, segCount, names);

            _title.text = $"本轮结算 · {_runner.CurrentRoundName}";
            SetMetric(0, panels.Score);
            SetMetric(1, panels.Accuracy);
            SetMetric(2, panels.Speed);
            SetMetric(3, panels.Overshoot);
            SetMetric(4, panels.Undershoot);
            SetMetric(5, panels.Offset);

            // 英雄区：副行一次构建；大得分从 0 起 count-up
            _heroSub.text = $"命中 {r.Accuracy:P1} · {r.Hits}/{r.Shots}";
            _countTarget = r.Score;
            _countTime = 0f;
            _countShown = 0;
            _heroScore.text = "0";
            _countActive = true;

            // 新纪录：轮末历史已含本局，>= 即并列或刷新最佳；读失败回退空历史（Load 容错）
            var history = PersistenceService.Load<HistoryData>(PersistenceService.HistoryPath);
            _recordBadge.gameObject.SetActive(r.Score > 0 && r.Score >= HistoryAnalysis.BestScore(history));

            _suggestion.text = blocks.Suggestion;

            // 雷达六轴与条形归一化全走 Pure ChartMath（G1 契约），页面不自算
            ChartMath.RadarValues(r, _radarValues);
            _radar.SetData(_radarValues);

            int dataCount = segCount < _barScores.Length ? segCount : _barScores.Length;
            for (int i = 0; i < dataCount; i++)
            {
                _barScores[i] = segs[i].Score;
            }
            ChartMath.BarFractions(_barScores, dataCount, _barFractions);
            int rowCount = dataCount < SegmentRows ? dataCount : SegmentRows;
            _bars.SetData(_barFractions, rowCount);

            // 分项行文案：段名空时按"项目{i+1}"兜底（与 ResultAdvisor 同规则）
            for (int i = 0; i < SegmentRows; i++)
            {
                bool on = i < rowCount;
                _segmentNames[i].gameObject.SetActive(on);
                _segmentValues[i].gameObject.SetActive(on);
                if (!on) continue;
                _segmentNames[i].text = !string.IsNullOrEmpty(names[i]) ? names[i] : $"项目{i + 1}";
                var s = segs[i];
                _segmentValues[i].text = $"{s.Score} 分 · 命中 {s.Accuracy:P1}";
            }

            _built = true;
        }

        private void SetMetric(int i, MetricPanel panel)
        {
            _metricTitles[i].text = panel.Title;
            _metricValues[i].text = panel.Value;
            _metricHints[i].text = panel.Hint;
        }

        // count-up：0→Score 500ms 线性；空格或鼠标左键立即跳到终值；结束后 Update 零字符串操作
        private void UpdateCountUp()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            bool skip = (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame);
            _countTime += Time.unscaledDeltaTime;
            if (skip || _countTime >= CountUpDuration)
            {
                _countActive = false;
                if (_countShown != _countTarget)
                {
                    _countShown = _countTarget;
                    _heroScore.text = _countTarget.ToString();
                }
                return;
            }
            int shown = (int)(_countTarget * (_countTime / CountUpDuration));
            if (shown != _countShown)
            {
                _countShown = shown;
                _heroScore.text = shown.ToString();
            }
        }

        private void BuildUi()
        {
            _canvasRoot = new GameObject("ResultsCanvas");
            _canvas = _canvasRoot.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 20; // 首页 10 之上
            var scaler = _canvasRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRoot.AddComponent<GraphicRaycaster>();
            _canvas.enabled = false; // Start 找到依赖后由 Update 守卫首次点亮，避免空引用闪烁

            // activeInputHandler=Both 下 StandaloneInputModule 可用；场景已有 EventSystem 则复用
            if (FindObjectOfType<EventSystem>() == null)
            {
                _ownedEventSystem = new GameObject("EventSystem");
                _ownedEventSystem.AddComponent<EventSystem>();
                _ownedEventSystem.AddComponent<StandaloneInputModule>();
            }

            // 全屏背景（拉伸锚点）
            var background = CreateImage("Background", _canvasRoot.transform, UiTheme.Background);
            Stretch(background.rectTransform);

            // 中央列：固定 anchoredPosition/sizeDelta 布局，不用 LayoutGroup
            // 总高 44+130+264+150+64+52+16×5 = 784，垂直居中
            float columnHeight = TitleHeight + HeroHeight + MiddleHeight + SegmentHeight +
                SuggestionHeight + UiTheme.ButtonHeight + UiTheme.Spacing * 5f;
            var column = CreateRect("Column", _canvasRoot.transform);
            column.anchorMin = new Vector2(0.5f, 0.5f);
            column.anchorMax = new Vector2(0.5f, 0.5f);
            column.pivot = new Vector2(0.5f, 0.5f);
            column.anchoredPosition = Vector2.zero;
            column.sizeDelta = new Vector2(ColumnWidth, columnHeight);

            float y = 0f;

            // 标题行：左「本轮结算 · {轮名}」；右「新纪录!」角标（仅新纪录时启用）
            _title = CreateText("Title", column, string.Empty, UiTheme.FontTitle, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(_title.rectTransform, 0f, y, ColumnWidth - 300f, TitleHeight);
            _recordBadge = CreateText("RecordBadge", column, "新纪录!", UiTheme.FontBody, UiTheme.Accent, TextAlignmentOptions.MidlineRight);
            PlaceTopLeft(_recordBadge.rectTransform, ColumnWidth - 300f, y, 300f, TitleHeight);
            _recordBadge.gameObject.SetActive(false);
            y += TitleHeight + UiTheme.Spacing;

            // 英雄面板：Panel 底 + 左侧琥珀刻度条 + 中央大得分（count-up）+ 命中副行
            var hero = CreatePanel("HeroPanel", column, y, ColumnWidth, HeroHeight, true);
            _heroScore = CreateNumberText("HeroScore", hero, string.Empty, UiTheme.FontHero, UiTheme.Accent, TextAlignmentOptions.Center);
            PlaceTopLeft(_heroScore.rectTransform, 0f, 2f, ColumnWidth, 88f);
            _heroSub = CreateText("HeroSub", hero, string.Empty, UiTheme.FontBody, UiTheme.TextSecondary, TextAlignmentOptions.Center);
            PlaceTopLeft(_heroSub.rectTransform, 0f, 92f, ColumnWidth, 32f);
            y += HeroHeight + UiTheme.Spacing;

            // 中部行：左 3×2 指标网格（864 宽）+ 右雷达面板（320 宽）
            var middle = CreateRect("MiddleRow", column);
            PlaceTopLeft(middle, 0f, y, ColumnWidth, MiddleHeight);
            for (int i = 0; i < 6; i++)
            {
                float mx = (i % 3) * (MetricWidth + MetricGap);
                float my = (i / 3) * (MetricHeight + MetricGap);
                BuildMetricPanel(middle, i, mx, my);
            }
            BuildRadarPanel(middle, ColumnWidth - RadarPanelWidth);
            y += MiddleHeight + UiTheme.Spacing;

            // 分项面板：标题 + 4 行（段名 170 + BarChart 条区 + 右侧数值 200）
            var segment = CreatePanel("SegmentPanel", column, y, ColumnWidth, SegmentHeight, false);
            var segTitle = CreateText("SegmentTitle", segment, "分项得分", UiTheme.FontSubtitle, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(segTitle.rectTransform, Inset, 8f, 400f, 22f);
            const float rowAreaTop = 34f;
            float rowAreaHeight = SegmentHeight - rowAreaTop - 8f;
            float rowHeight = rowAreaHeight / SegmentRows;
            float barX = Inset + 170f + Inset;
            float valueX = ColumnWidth - Inset - 200f;
            _bars = CreateRect("SegmentBars", segment).gameObject.AddComponent<BarChart>();
            _bars.raycastTarget = false;
            PlaceTopLeft(_bars.rectTransform, barX, rowAreaTop, valueX - Inset - barX, rowAreaHeight);
            for (int i = 0; i < SegmentRows; i++)
            {
                float ry = rowAreaTop + i * rowHeight;
                _segmentNames[i] = CreateText($"SegmentName{i}", segment, string.Empty, UiTheme.FontBody, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
                PlaceTopLeft(_segmentNames[i].rectTransform, Inset, ry, 170f, rowHeight);
                _segmentValues[i] = CreateText($"SegmentValue{i}", segment, string.Empty, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineRight);
                PlaceTopLeft(_segmentValues[i].rectTransform, valueX, ry, 200f, rowHeight);
            }
            y += SegmentHeight + UiTheme.Spacing;

            // 建议面板：Panel 底 + 刻度条 + 居中琥珀建议
            var suggestionPanel = CreatePanel("SuggestionPanel", column, y, ColumnWidth, SuggestionHeight, true);
            _suggestion = CreateText("Suggestion", suggestionPanel, string.Empty, UiTheme.FontBody, UiTheme.Accent, TextAlignmentOptions.Center);
            PlaceTopLeft(_suggestion.rectTransform, Inset + UiTheme.AccentBarWidth, 0f, ColumnWidth - (Inset + UiTheme.AccentBarWidth) * 2f, SuggestionHeight);
            y += SuggestionHeight + UiTheme.Spacing;

            // 按钮行：主「再来一局」（琥珀底）+ 次「返回首页」（Panel 底），240×52 间距 24 居中
            float buttonsX = (ColumnWidth - (ButtonWidth * 2f + ButtonGap)) * 0.5f;
            CreateButton("RestartButton", column, "再来一局", buttonsX, y, UiTheme.Accent, UiTheme.Background, () => _runner.Restart());
            CreateButton("BackButton", column, "返回首页", buttonsX + ButtonWidth + ButtonGap, y, UiTheme.Panel, UiTheme.TextPrimary, () => _runner.BackToIdle());
        }

        // 单指标面板：标题左上内缩(12,8) + 大数值居中(y+30 高50) + 解读底部内缩12 高36 自动换行
        private void BuildMetricPanel(RectTransform parent, int index, float x, float top)
        {
            var panel = CreateImage($"Metric{index}", parent, UiTheme.Panel);
            PlaceTopLeft(panel.rectTransform, x, top, MetricWidth, MetricHeight);
            AddBorder(panel);

            _metricTitles[index] = CreateText("Title", panel.rectTransform, string.Empty, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(_metricTitles[index].rectTransform, Inset, 8f, MetricWidth - Inset * 2f, 20f);
            _metricValues[index] = CreateNumberText("Value", panel.rectTransform, string.Empty, UiTheme.FontBigNumber, UiTheme.TextPrimary, TextAlignmentOptions.Center);
            PlaceTopLeft(_metricValues[index].rectTransform, 0f, 30f, MetricWidth, 50f);
            _metricHints[index] = CreateText("Hint", panel.rectTransform, string.Empty, UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.TopLeft);
            PlaceTopLeft(_metricHints[index].rectTransform, Inset, MetricHeight - Inset - 36f, MetricWidth - Inset * 2f, 36f);
        }

        // 雷达面板：标题「能力图」+ RadarChart 220×220 居中偏下 + 六轴标签环绕
        private void BuildRadarPanel(RectTransform parent, float x)
        {
            var panel = CreateImage("RadarPanel", parent, UiTheme.Panel);
            PlaceTopLeft(panel.rectTransform, x, 0f, RadarPanelWidth, MiddleHeight);
            AddBorder(panel);

            var title = CreateText("RadarTitle", panel.rectTransform, "能力图", UiTheme.FontSubtitle, UiTheme.TextPrimary, TextAlignmentOptions.MidlineLeft);
            PlaceTopLeft(title.rectTransform, Inset, 8f, RadarPanelWidth - Inset * 2f, 22f);

            // 图心略低于面板几何中心；标签距取 120（spec 约 130，收敛到面板内避免越界）
            Vector2 chartCenter = new Vector2(RadarPanelWidth * 0.5f, 136f);
            _radar = CreateRect("Radar", panel.rectTransform).gameObject.AddComponent<RadarChart>();
            _radar.raycastTarget = false;
            var radarRect = _radar.rectTransform;
            radarRect.anchorMin = new Vector2(0f, 1f);
            radarRect.anchorMax = new Vector2(0f, 1f);
            radarRect.pivot = new Vector2(0.5f, 0.5f);
            radarRect.anchoredPosition = new Vector2(chartCenter.x, -chartCenter.y);
            radarRect.sizeDelta = new Vector2(RadarSize, RadarSize);

            const float labelDistance = 120f;
            for (int i = 0; i < 6; i++)
            {
                float rad = (90f - 60f * i) * Mathf.Deg2Rad;
                var label = CreateText($"RadarLabel{i}", panel.rectTransform, RadarLabels[i], UiTheme.FontHint, UiTheme.TextSecondary, TextAlignmentOptions.Center);
                var rect = label.rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = new Vector2(
                    chartCenter.x + Mathf.Cos(rad) * labelDistance,
                    -chartCenter.y + Mathf.Sin(rad) * labelDistance);
                rect.sizeDelta = new Vector2(48f, 18f);
            }
        }

        // 面板母题：Panel 底 + 1px 细边框；重点面板加左侧琥珀刻度条
        private RectTransform CreatePanel(string name, RectTransform parent, float top, float width, float height, bool accentBar)
        {
            var image = CreateImage(name, parent, UiTheme.Panel);
            PlaceTopLeft(image.rectTransform, 0f, top, width, height);
            AddBorder(image);
            if (accentBar) CreateAccentBar(image.rectTransform);
            return image.rectTransform;
        }

        private Button CreateButton(string name, RectTransform parent, string label, float x, float top, Color baseColor, Color textColor, UnityAction onClick)
        {
            var rect = CreateRect(name, parent);
            PlaceTopLeft(rect, x, top, ButtonWidth, UiTheme.ButtonHeight);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = Color.white; // 基色放 normalColor，ColorTint 直接乘出三态
            image.raycastTarget = true; // 按钮根 Image 是唯一接收射线的图形

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = baseColor;
            colors.highlightedColor = new Color(baseColor.r * 1.15f, baseColor.g * 1.15f, baseColor.b * 1.15f, baseColor.a);
            colors.pressedColor = new Color(baseColor.r * 0.8f, baseColor.g * 0.8f, baseColor.b * 0.8f, baseColor.a);
            colors.disabledColor = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * 0.5f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            button.colors = colors;
            button.onClick.AddListener(onClick);

            var text = CreateText("Label", rect, label, UiTheme.FontBody, textColor, TextAlignmentOptions.Center);
            PlaceTopLeft(text.rectTransform, 0f, 0f, ButtonWidth, UiTheme.ButtonHeight);
            return button;
        }

        private static void AddBorder(Image panel)
        {
            // 直角 + 1px 细边框（PLAN §4.1 面板母题）
            var outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = UiTheme.Border;
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static void CreateAccentBar(RectTransform parent)
        {
            // 左侧琥珀刻度条：贴左缘、随父高度拉伸
            var bar = CreateImage("AccentBar", parent, UiTheme.Accent);
            var rect = bar.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(UiTheme.AccentBarWidth, 0f);
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            var rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var tmp = CreateTextCore(name, parent, text, fontSize, color, alignment);
            tmp.font = UiTheme.Font;
            return tmp;
        }

        // 大数字/指标数值专用：等宽数字字体（Value 全 ASCII，G0 契约）
        private static TextMeshProUGUI CreateNumberText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var tmp = CreateTextCore(name, parent, text, fontSize, color, alignment);
            tmp.font = UiTheme.NumberFont;
            return tmp;
        }

        private static TextMeshProUGUI CreateTextCore(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            var rect = CreateRect(name, parent);
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableWordWrapping = true;
            tmp.raycastTarget = false;
            tmp.text = text;
            return tmp;
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float top, float width, float height)
        {
            // 以父级左上为基准的固定坐标：各分辨率下布局一致
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}